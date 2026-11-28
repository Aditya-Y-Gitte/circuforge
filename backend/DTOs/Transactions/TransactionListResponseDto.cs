using backend.DTOs.Common;

namespace backend.DTOs.Transactions;

/// <summary>Represents a paginated transaction response.</summary>
public class TransactionListResponseDto : PaginationResponseDto<TransactionDto> { }
