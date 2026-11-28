## DTO structure
```
DTOs/ ✅
│
├── Common/
│   ├── PaginationRequestDto.cs
│   ├── PaginationResponseDto.cs
│   ├── ApiResponseDto.cs
│   └── DropdownDto.cs
│
├── Auth/
│   ├── LoginRequestDto.cs
│   ├── LoginResponseDto.cs
│   ├── RegisterUserDto.cs
│   ├── RefreshTokenDto.cs
│   ├── ChangePasswordDto.cs
│   └── ForgotPasswordDto.cs
│
├── Users/
│   ├── UserDto.cs
│   ├── CreateUserDto.cs
│   ├── UpdateUserDto.cs
│   └── UserDetailsDto.cs
│
├── Roles/
│   ├── RoleDto.cs
│   ├── CreateRoleDto.cs
│   └── AssignRoleDto.cs
│
├── Masters/
│   │
│   ├── Sectors/
│   │   ├── SectorDto.cs
│   │   ├── CreateSectorDto.cs
│   │   └── UpdateSectorDto.cs
│   │
│   ├── WasteCategories/
│   │   ├── WasteCategoryDto.cs
│   │   ├── CreateWasteCategoryDto.cs
│   │   └── UpdateWasteCategoryDto.cs
│   │
│   ├── WasteTypes/
│   │   ├── WasteTypeDto.cs
│   │   ├── CreateWasteTypeDto.cs
│   │   └── UpdateWasteTypeDto.cs
│   │
│   ├── Units/
│   │   ├── UnitDto.cs
│   │   ├── CreateUnitDto.cs
│   │   └── UpdateUnitDto.cs
│   │
│   └── Locations/
│       ├── LocationDto.cs
│       ├── CreateLocationDto.cs
│       └── UpdateLocationDto.cs
│
├── Industry/
│   ├── IndustryDto.cs
│   ├── CreateIndustryDto.cs
│   ├── UpdateIndustryDto.cs
│   ├── IndustryDetailsDto.cs
│   └── IndustrySummaryDto.cs
│
├── Plants/
│   ├── PlantDto.cs
│   ├── CreatePlantDto.cs
│   ├── UpdatePlantDto.cs
│   └── PlantDetailsDto.cs
│
├── ContactPersons/
│   ├── ContactPersonDto.cs
│   ├── CreateContactPersonDto.cs
│   └── UpdateContactPersonDto.cs
│
├── IndustryDocuments/
│   ├── IndustryDocumentDto.cs
│   └── UploadIndustryDocumentDto.cs
│
├── ESGProfiles/
│   ├── ESGProfileDto.cs
│   ├── CreateESGProfileDto.cs
│   └── UpdateESGProfileDto.cs
│
├── WasteInventory/
│   ├── WasteInventoryDto.cs
│   ├── CreateWasteInventoryDto.cs
│   ├── UpdateWasteInventoryDto.cs
│   └── WasteInventoryDetailsDto.cs
│
├── MaterialPassports/
│   ├── MaterialPassportDto.cs
│   ├── CreateMaterialPassportDto.cs
│   └── UpdateMaterialPassportDto.cs
│
├── WasteCertificates/
│   ├── WasteCertificateDto.cs
│   └── UploadWasteCertificateDto.cs
│
├── Marketplace/
│   ├── MarketplaceListingDto.cs
│   ├── CreateMarketplaceListingDto.cs
│   ├── UpdateMarketplaceListingDto.cs
│   ├── MarketplaceSearchDto.cs
│   └── MarketplaceListingDetailsDto.cs
│
├── Inquiries/
│   ├── MarketplaceInquiryDto.cs
│   └── CreateMarketplaceInquiryDto.cs
│
├── Exchange/
│   ├── ExchangeMatchDto.cs
│   ├── ExchangeProposalDto.cs
│   ├── CreateExchangeProposalDto.cs
│   ├── UpdateExchangeProposalDto.cs
│   └── ExchangeAgreementDto.cs
│
├── Transactions/
│   ├── TransactionDto.cs
│   ├── CreateTransactionDto.cs
│   ├── UpdateTransactionDto.cs
│   └── TransactionDetailsDto.cs
│
├── Payments/
│   ├── PaymentDto.cs
│   ├── CreatePaymentDto.cs
│   └── UpdatePaymentStatusDto.cs
│
├── Shipments/
│   ├── ShipmentDto.cs
│   ├── CreateShipmentDto.cs
│   └── UpdateShipmentStatusDto.cs
│
├── Compliance/
│   ├── ComplianceCertificateDto.cs
│   ├── ComplianceSubmissionDto.cs
│   ├── ComplianceReviewDto.cs
│   └── CorrectiveActionDto.cs
│
├── Notifications/
│   ├── NotificationDto.cs
│   ├── NotificationPreferenceDto.cs
│   └── CreateNotificationDto.cs
│
└── Audit/
    └── AuditLogDto.cs
```


## Service

```
Services/
│
├── Auth/
│   ├── IAuthService.cs
│   ├── AuthService.cs
│   ├── IJwtService.cs
│   └── JwtService.cs
│
├── Users/
│   ├── IUserService.cs
│   └── UserService.cs
│
├── Roles/
│   ├── IRoleService.cs
│   └── RoleService.cs
│
├── Masters/ ✅
│   ├── ISectorService.cs
│   ├── SectorService.cs
│   │
│   ├── IWasteCategoryService.cs
│   ├── WasteCategoryService.cs
│   │
│   ├── IWasteTypeService.cs
│   ├── WasteTypeService.cs
│   │
│   ├── IUnitService.cs
│   ├── UnitService.cs
│   │
│   ├── ILocationService.cs
│   └── LocationService.cs
│
├── Industries/ ✅
│   ├── IIndustryService.cs
│   ├── IndustryService.cs
│   │
│   ├── IPlantService.cs
│   ├── PlantService.cs
│   │
│   ├── IContactPersonService.cs
│   ├── ContactPersonService.cs
│   │
│   ├── IIndustryDocumentService.cs
│   ├── IndustryDocumentService.cs
│   │
│   ├── IESGProfileService.cs
│   └── ESGProfileService.cs
│
├── Waste/
│   ├── IWasteInventoryService.cs
│   ├── WasteInventoryService.cs
│   │
│   ├── IMaterialPassportService.cs
│   ├── MaterialPassportService.cs
│   │
│   ├── IWasteCertificateService.cs
│   └── WasteCertificateService.cs
│
├── Marketplace/
│   ├── IMarketplaceListingService.cs
│   ├── MarketplaceListingService.cs
│   │
│   ├── IMarketplaceInquiryService.cs
│   ├── MarketplaceInquiryService.cs
│   │
│   ├── IFavoriteListingService.cs
│   └── FavoriteListingService.cs
│
├── Exchange/
│   ├── IExchangeMatchService.cs
│   ├── ExchangeMatchService.cs
│   │
│   ├── IExchangeProposalService.cs
│   ├── ExchangeProposalService.cs
│   │
│   ├── IExchangeAgreementService.cs
│   └── ExchangeAgreementService.cs
│
├── Transactions/
│   ├── ITransactionService.cs
│   ├── TransactionService.cs
│   │
│   ├── IPaymentService.cs
│   ├── PaymentService.cs
│   │
│   ├── IShipmentService.cs
│   ├── ShipmentService.cs
│   │
│   ├── ITransactionDocumentService.cs
│   └── TransactionDocumentService.cs
│
├── Compliance/
│   ├── IComplianceCertificateService.cs
│   ├── ComplianceCertificateService.cs
│   │
│   ├── IComplianceSubmissionService.cs
│   ├── ComplianceSubmissionService.cs
│   │
│   ├── IComplianceReviewService.cs
│   ├── ComplianceReviewService.cs
│   │
│   ├── ICorrectiveActionService.cs
│   └── CorrectiveActionService.cs
│
├── Notifications/
│   ├── INotificationService.cs
│   ├── NotificationService.cs
│   │
│   ├── INotificationPreferenceService.cs
│   └── NotificationPreferenceService.cs
│
├── Audit/
│   ├── IAuditService.cs
│   └── AuditService.cs
│
├── Storage/
│   ├── IFileStorageService.cs
│   └── FileStorageService.cs
│
└── Infrastructure/
    ├── ICurrentUserService.cs
    ├── CurrentUserService.cs
    ├── IDateTimeProvider.cs
    └── DateTimeProvider.cs
```