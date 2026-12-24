using PiranhaCommerce.Core.Paging;

namespace PiranhaCommerce.Ecommerce;

public sealed record PublicReviewsDto(ReviewSummaryDto Summary, PagedResult<PublicReviewDto> Reviews);
