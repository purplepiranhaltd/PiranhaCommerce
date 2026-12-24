namespace PiranhaCommerce.Email.Smtp;

/// <summary>The wording the platform's own emails start with, until someone edits them.</summary>
public static class SmtpTemplateDefaults
{
    public sealed record Content(string Subject, string TextBody, string? HtmlBody = null);

    public static Content? Find(string key) => key switch
    {
        "order.confirmation" => new Content("Your order {{ reference }}", OrderConfirmationText),
        "customer.set-password" => new Content("Set your password", SetPasswordText),
        "customer.verify-email" => new Content("Confirm your email address", VerifyEmailText),
        "order.shipped" => new Content(
            "{% if complete %}Your order {{ reference }} is on its way{% else %}Part of your order {{ reference }} is on its way{% endif %}", OrderShippedText),
        "order.cancelled" => new Content("Your order {{ reference }} has been cancelled", OrderCancelledText),
        "order.refunded" => new Content("Your refund for order {{ reference }}", OrderRefundedText),
        "alert.unreconciled-payment" => new Content("Payment needs attention: {{ amount }} {{ currency }} ({{ provider }})", UnreconciledAlertText),
        "alert.dispute-opened" => new Content("Payment disputed: {{ amount }} {{ currency }} on order {{ orderReference }}", DisputeOpenedText),
        "alert.return-requested" => new Content("Return requested on order {{ orderReference }}", ReturnRequestedText),
        "return.answered" => new Content("{% if approved %}Your return for order {{ reference }} is approved{% else %}About your return for order {{ reference }}{% endif %}", ReturnAnsweredText),
        "stock.back-in-stock" => new Content("{{ productName }} is back in stock", BackInStockText),
        "review.replied" => new Content("{{ productName }}: the shop replied to your review", ReviewRepliedText),
        "alert.low-stock" => new Content("Low stock: {{ count }} {% if count == 1 %}product{% else %}products{% endif %} at {{ level }} or fewer", LowStockText),
        _ => null,
    };

    private const string ReviewRepliedText = """
        Hello {{ displayName }},

        Thank you for reviewing {{ productName }}. The shop has replied:

        {{ reply }}
        {% if published -%}
        Your review and our reply are on the product page.
        {%- else -%}
        Your review and our reply will appear on the product page once your review has been approved.
        {%- endif %}
        """;

    private const string LowStockText = """
        These products on sale have run low (at {{ level }} or fewer on hand across every location):

        {% for p in products -%}
        {{ p.quantity }} left: {{ p.name }} ({{ p.sku }})
        {% endfor %}
        You will not be told about them again until they have been restocked above {{ level }}. The Low stock page in the admin shows the same list at any level.
        """;

    private const string BackInStockText = """
        Good news: {{ productName }} is back in stock.

        You asked us to tell you when it could be bought again. This is the only email we will send about it, and stock can sell quickly.
        {% if unsubscribeUrl %}
        If you no longer want to hear about it, you can cancel your request here: {{ unsubscribeUrl }}
        {% endif %}
        """;

    private const string DisputeOpenedText = """
        A buyer has disputed a payment with their bank.

        Order: {{ orderReference }}
        Amount: {{ amount }} {{ currency }}
        {% if reason -%}
        Reason given: {{ reason }}
        {% endif -%}
        {% if respondBy -%}
        Answer by: {{ respondBy }}
        {% endif %}
        Respond in {{ provider }}'s own dashboard (dispute {{ providerReference }}). If the dispute is lost the amount is taken back and recorded as a refund on the order.
        """;

    private const string ReturnRequestedText = """
        A buyer has asked to send goods back from order {{ orderReference }}.

        Reason: {{ reason }}

        {% for line in lines -%}
        {{ line.quantity }} x {{ line.name }} ({{ line.sku }})
        {% endfor %}
        Open the order in the admin to approve or turn it down.
        """;

    private const string ReturnAnsweredText = """
        {% if approved -%}
        We have approved your request to send back items from order {{ reference }}.
        {%- else -%}
        We are sorry, we cannot take back the items you asked about on order {{ reference }}.
        {%- endif %}

        {% for line in lines -%}
        {{ line.quantity }} x {{ line.name }}
        {% endfor %}
        {% if note -%}
        {{ note }}
        {% endif -%}
        """;

    private const string OrderConfirmationText = """
        Thank you for your order {{ reference }}.

        {% for line in lines -%}
        {{ line.quantity }} x {{ line.name }} ({{ line.sku }})  {{ line.total }} {{ currency }}
        {% endfor %}
        Subtotal: {{ subtotal }} {{ currency }}
        {% if discount -%}
        Discount{% if promotionCode %} ({{ promotionCode }}){% endif %}: -{{ discount }} {{ currency }}
        {% endif -%}
        {% if shippingMethod or shipping != "0.00" -%}
        Shipping{% if shippingMethod %} ({{ shippingMethod }}){% endif %}: {{ shipping }} {{ currency }}
        {% endif -%}
        {% if taxes.size > 0 -%}
        {% for t in taxes -%}
        {{ t.name }} ({{ t.rate }}%): {{ t.amount }} {{ currency }}
        {% endfor -%}
        {% elsif tax != "0.00" -%}
        Tax: {{ tax }} {{ currency }}
        {% endif -%}
        Total: {{ total }} {{ currency }}
        {% if paid -%}
        Paid: {{ paid }} {{ currency }}
        Still to pay: {{ stillToPay }} {{ currency }}
        {% endif %}
        {% if shippingAddress.size > 0 -%}
        Delivering to:
        {% for l in shippingAddress -%}
        {{ l }}
        {% endfor -%}
        {% endif -%}
        """;

    private const string OrderShippedText = """
        {% if complete -%}
        Your order {{ reference }} has been sent.
        {% else -%}
        Part of your order {{ reference }} has been sent.
        {% endif %}
        In this parcel:
        {% for line in lines -%}
        {{ line.quantity }} x {{ line.name }}{% if line.sku %} ({{ line.sku }}){% endif %}
        {% endfor %}
        {% if carrier or trackingNumber -%}
        {% if carrier %}Carrier: {{ carrier }}
        {% endif -%}
        {% if trackingNumber %}Tracking number: {{ trackingNumber }}
        {% endif -%}
        {% endif -%}
        {% if trackingUrl -%}
        Track it here: {{ trackingUrl }}
        {% endif -%}
        {% if stillToSend.size > 0 %}
        Still to come:
        {% for line in stillToSend -%}
        {{ line.quantity }} x {{ line.name }}{% if line.sku %} ({{ line.sku }}){% endif %}
        {% endfor -%}
        {% endif -%}
        {% if shippingAddress.size > 0 %}
        Delivering to:
        {% for l in shippingAddress -%}
        {{ l }}
        {% endfor -%}
        {% endif -%}
        """;

    private const string OrderCancelledText = """
        Your order {{ reference }} ({{ total }} {{ currency }}) has been cancelled.
        {% if stillToRefund %}
        You paid {{ stillToRefund }} {{ currency }} that has not been returned yet. We will refund it to you; it can take a few days to appear.
        {% endif %}
        If you did not expect this, please reply to this email.
        """;

    private const string OrderRefundedText = """
        We have refunded {{ amount }} {{ currency }} on your order {{ reference }}.

        Refunded so far: {{ totalRefunded }} {{ currency }} of {{ orderTotal }} {{ currency }}.

        It can take a few days to appear on your statement.
        """;

    private const string UnreconciledAlertText = """
        {{ provider }} confirmed {{ amount }} {{ currency }} ({{ kind }}) that could not be booked against an order.

        {% if orderReference -%}
        Order: {{ orderReference }}
        {% else -%}
        Order: not found
        {% endif -%}
        Reason: {{ reason }}
        {{ provider }} reference: {{ providerReference }}

        Open the admin, Orders > Unreconciled payments, to retry it or mark it dealt with.
        """;

    private const string VerifyEmailText = """
        Please confirm this email address to finish setting up your account.

        {% if link -%}
        Confirm it here:
        {{ link }}
        {% else -%}
        Your code is:
        {{ code }}
        {% endif %}
        This works once and expires in {{ expiresInMinutes }} minutes. If it was not you, ignore this email: no account is used until it is confirmed.
        """;

    private const string SetPasswordText = """
        Someone asked to set a password for this email address.

        {% if link -%}
        Choose a password here:
        {{ link }}
        {% else -%}
        Your code is:
        {{ code }}
        {% endif %}
        This works once and expires in {{ expiresInMinutes }} minutes. If it was not you, ignore this email: nothing changes.
        """;
}
