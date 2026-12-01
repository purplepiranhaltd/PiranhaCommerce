#!/usr/bin/env bash
# One-time set-up for deploying PiranhaCommerce to Azure from GitHub Actions. Run it yourself, signed in with `az login` as someone who may
# create resource groups, app registrations and role assignments in BOTH subscriptions. Nothing here runs in a pipeline.
#
# It creates:
#   - the resource group PiranhaCommerce (app subscription),
#   - an app registration with GitHub federated credentials (no secret is created),
#   - the least access the workflows need, scoped to the resources they touch.
# Read it before you run it. Safe to run again.
set -euo pipefail

# Not kept in the repository. Set them in your shell first, for example:
#   export APP_SUB=<subscription id of the web apps and storage>
#   export SQL_SUB=<subscription id of the SQL server>
#   export SQL_SERVER=<SQL server name, without .database.windows.net>
#   export SQL_POOL=<its elastic pool name>
: "${APP_SUB:?Set APP_SUB (the subscription of the web apps and storage)}"
: "${SQL_SUB:?Set SQL_SUB (the subscription of the SQL server)}"
: "${SQL_SERVER:?Set SQL_SERVER (the SQL server name)}"
: "${SQL_POOL:?Set SQL_POOL (the elastic pool name)}"
LOCATION="uksouth"
RG="PiranhaCommerce"
PLAN_RG="PROD-APP"; PLAN="puruksapp01"
SQL_RG="PROD-SQL"
REPO="purplepiranhaltd/PiranhaCommerce"
APP_NAME="github-piranhacommerce-deploy"


# Running a deployment in a resource group needs the right to deploy, which roles such as "DNS Zone Contributor" or the SQL roles below do not include.
# A custom role gives only that (and reading the group), assignable to that one resource group.
grant_deployments() {  # subscription, resource group
  local sub="$1" rg="$2" role="PiranhaCommerce deployments ($2)" scope="/subscriptions/$1/resourceGroups/$2"
  if [ -z "$(az role definition list --subscription "$sub" --name "$role" --query "[].name" -o tsv)" ]; then
    az role definition create --subscription "$sub" --output none --role-definition "{\"Name\":\"$role\",\"Description\":\"Run and preview deployments in this resource group. Nothing else.\",\"Actions\":[\"Microsoft.Resources/deployments/*\",\"Microsoft.Resources/subscriptions/resourceGroups/read\"],\"AssignableScopes\":[\"$scope\"]}"
  fi
  # A new role can take a short while to be visible everywhere.
  for attempt in 1 2 3 4 5 6; do
    if az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "$role" --scope "$scope" --output none 2>/dev/null; then return 0; fi
    sleep 20
  done
  echo "Could not assign the role $role" >&2; return 1
}

echo "1. Resource group $RG"
az group create --subscription "$APP_SUB" --name "$RG" --location "$LOCATION" --output none

echo "2. App registration $APP_NAME"
CLIENT_ID=$(az ad app list --display-name "$APP_NAME" --query "[0].appId" -o tsv)
if [ -z "$CLIENT_ID" ]; then CLIENT_ID=$(az ad app create --display-name "$APP_NAME" --query appId -o tsv); fi
az ad sp show --id "$CLIENT_ID" --output none 2>/dev/null || az ad sp create --id "$CLIENT_ID" --output none
SP_ID=$(az ad sp show --id "$CLIENT_ID" --query id -o tsv)

echo "3. Federated credentials (one per GitHub environment; no pull_request credential, so a pull request can never sign in)"
# GitHub can put the numeric ids of the owner and repository in the subject ("repo:owner@id/name@id:..."). Ask GitHub which form this repository uses.
SUBJECT_PREFIX=$(gh api "repos/$REPO/actions/oidc/customization/sub" --jq 'if .use_immutable_subject == true then "immutable" else "plain" end' 2>/dev/null || echo plain)
if [ "$SUBJECT_PREFIX" = "immutable" ]; then
  OWNER_ID=$(gh api "repos/$REPO" --jq .owner.id); REPO_ID=$(gh api "repos/$REPO" --jq .id)
  PREFIX="repo:${REPO%%/*}@$OWNER_ID/${REPO##*/}@$REPO_ID"
else
  PREFIX="repo:$REPO"
fi
for env in infra staging production; do
  name="github-$env"
  params="{\"name\":\"$name\",\"issuer\":\"https://token.actions.githubusercontent.com\",\"subject\":\"$PREFIX:environment:$env\",\"audiences\":[\"api://AzureADTokenExchange\"]}"
  if [ -z "$(az ad app federated-credential list --id "$CLIENT_ID" --query "[?name=='$name'].name" -o tsv)" ]; then
    az ad app federated-credential create --id "$CLIENT_ID" --parameters "$params" --output none
  else
    az ad app federated-credential update --id "$CLIENT_ID" --federated-credential-id "$name" --parameters "$params" --output none
  fi
done

echo "4. Access in the app subscription"
RG_ID="/subscriptions/$APP_SUB/resourceGroups/$RG"
PLAN_ID="/subscriptions/$APP_SUB/resourceGroups/$PLAN_RG/providers/Microsoft.Web/serverfarms/$PLAN"
# Manage everything in the new resource group, and hand out the one role the apps need on their storage.
az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "Contributor" --scope "$RG_ID" --output none
az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "Role Based Access Control Administrator" --scope "$RG_ID" \
  --condition "((!(ActionMatches{'Microsoft.Authorization/roleAssignments/write'})) OR (@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {ba92f5b4-2d11-453d-a403-e96b0029c9fe})) AND ((!(ActionMatches{'Microsoft.Authorization/roleAssignments/delete'})) OR (@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {ba92f5b4-2d11-453d-a403-e96b0029c9fe}))" \
  --condition-version "2.0" --output none
# Put apps on the shared plan, and nothing else on it.
az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "Contributor" --scope "$PLAN_ID" --output none

# Create the DNS records for the custom domains, in these two zones only.
for zone in piranhacommerce.com piranhacommerce.co.uk; do
  az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "DNS Zone Contributor"     --scope "/subscriptions/$APP_SUB/resourceGroups/PROD-DNS/providers/Microsoft.Network/dnszones/$zone" --output none
done
grant_deployments "$APP_SUB" PROD-DNS   # the DNS records are deployed in a nested deployment there

echo "5. The two databases, and access in the SQL subscription"
SQL_ID="/subscriptions/$SQL_SUB/resourceGroups/$SQL_RG/providers/Microsoft.Sql/servers/$SQL_SERVER"
# You create them here, as yourself, so that the pipeline never needs a role that covers the whole server: other databases live on it.
# (Roles such as "SQL DB Contributor" on a server let their holder change and delete every database on it.)
az deployment group create --subscription "$SQL_SUB" --resource-group "$SQL_RG" --name piranhacommerce-sql   --template-file "$(dirname "$0")/sql.bicep" --parameters serverName="$SQL_SERVER" poolName="$SQL_POOL" --output none

# Creates a custom role in the SQL subscription if it is not there yet. It can be assigned only inside the SQL resource group.
define_sql_role() {  # name, description, actions as a JSON list without brackets
  if [ -z "$(az role definition list --subscription "$SQL_SUB" --name "$1" --query "[].name" -o tsv)" ]; then
    az role definition create --subscription "$SQL_SUB" --output none       --role-definition "{\"Name\":\"$1\",\"Description\":\"$2\",\"Actions\":[$3],\"AssignableScopes\":[\"/subscriptions/$SQL_SUB/resourceGroups/$SQL_RG\"]}"
  fi
}
assign_role() {  # role, scope
  # A new role can take a short while to be visible everywhere.
  for attempt in 1 2 3 4 5 6 7 8 9; do
    if az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal --role "$1" --scope "$2" --output none 2>/dev/null; then return 0; fi
    sleep 20
  done
  echo "Could not assign the role $1" >&2; return 1
}

define_sql_role "PiranhaCommerce SQL server read" "Read the SQL server and its elastic pools, as deploying the databases needs. Changes nothing."   '"Microsoft.Sql/servers/read","Microsoft.Sql/servers/elasticPools/read"'
define_sql_role "PiranhaCommerce SQL databases" "Read and update a database. Assigned to individual databases only."   '"Microsoft.Sql/servers/databases/read","Microsoft.Sql/servers/databases/write"'
# A migration may need to let its GitHub runner through the SQL firewall for a few minutes. Azure cannot limit this to certain rule names or
# addresses: whoever holds it can open or remove any firewall rule on the server. The pipeline's script only touches rules named "github-deploy-*".
define_sql_role "PiranhaCommerce SQL firewall" "Read, add and remove the SQL server's firewall rules. Nothing else."   '"Microsoft.Sql/servers/firewallRules/read","Microsoft.Sql/servers/firewallRules/write","Microsoft.Sql/servers/firewallRules/delete"'

assign_role "PiranhaCommerce SQL server read" "$SQL_ID"
assign_role "PiranhaCommerce SQL firewall" "$SQL_ID"
for database in piranhacommerce_live piranhacommerce_staging; do   # these two and no other
  assign_role "PiranhaCommerce SQL databases" "$SQL_ID/databases/$database"
done
grant_deployments "$SQL_SUB" "$SQL_RG"

TENANT_ID=$(az account show --query tenantId -o tsv)
cat <<EOF

Done. Two more steps are yours, in order:
  a) Run the "Infrastructure" workflow once. It creates the web apps and storage.
  b) In EACH of the two new databases (piranhacommerce_staging, piranhacommerce_live) run infra/sql/grant-access.sql yourself, as an Entra
     administrator of the SQL server. The pipeline is deliberately NOT a server administrator: it only becomes db_owner of these two databases.

Create these three GitHub environments (Settings > Environments): infra, staging, production.
Add REVIEWERS to production (and to infra), so nothing reaches production or changes the infrastructure without approval.

In each environment add these secrets (secrets, not variables, so they are masked in logs):
  AZURE_CLIENT_ID             $CLIENT_ID
  AZURE_TENANT_ID             $TENANT_ID
  AZURE_APP_SUBSCRIPTION_ID   $APP_SUB
  AZURE_SQL_SUBSCRIPTION_ID   $SQL_SUB
  SQL_SERVER_NAME             $SQL_SERVER
  SQL_POOL_NAME               $SQL_POOL
In the infra environment also add the two signing keys (each 32+ random characters, different from each other):
  JWT_SIGNING_KEY_PRODUCTION
  JWT_SIGNING_KEY_STAGING
EOF
