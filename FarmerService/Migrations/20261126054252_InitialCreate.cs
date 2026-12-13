using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmerService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Farmers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nic = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FarmSizeAcres = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MainCrops = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Farmers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CropListings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FarmerId = table.Column<int>(type: "int", nullable: false),
                    CropName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Variety = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PricePerUnit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HarvestDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AvailableUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PickupLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CropListings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CropListings_Farmers_FarmerId",
                        column: x => x.FarmerId,
                        principalTable: "Farmers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplyRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FarmerId = table.Column<int>(type: "int", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeliveryLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PreferredDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OfficerSyncStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OfficerSyncAttempts = table.Column<int>(type: "int", nullable: false),
                    LastOfficerSyncAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastOfficerSyncError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupplierNotifyStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LastSupplierNotifyError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VerificationReference = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    VerificationRemarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VerificationDecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedByOfficerId = table.Column<int>(type: "int", nullable: true),
                    VerifiedByOfficerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyRequests_Farmers_FarmerId",
                        column: x => x.FarmerId,
                        principalTable: "Farmers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BuyerInquiries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CropListingId = table.Column<int>(type: "int", nullable: false),
                    InquirerType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InquirerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    InquirerEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InquirerPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OfferedPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FarmerReply = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RepliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuyerInquiries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BuyerInquiries_CropListings_CropListingId",
                        column: x => x.CropListingId,
                        principalTable: "CropListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApprovedQuotations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplyRequestId = table.Column<int>(type: "int", nullable: false),
                    SourceQuotationId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StockQuantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EstimatedDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Suitability = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SuitabilityNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsSelected = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovedQuotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovedQuotations_SupplyRequests_SupplyRequestId",
                        column: x => x.SupplyRequestId,
                        principalTable: "SupplyRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SupplyRequestId = table.Column<int>(type: "int", nullable: false),
                    FarmerId = table.Column<int>(type: "int", nullable: false),
                    ApprovedQuotationId = table.Column<int>(type: "int", nullable: false),
                    SourceQuotationId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeliveryLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveryInstructions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupplierSyncStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SupplierSyncAttempts = table.Column<int>(type: "int", nullable: false),
                    LastSupplierSyncAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSupplierSyncError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_ApprovedQuotations_ApprovedQuotationId",
                        column: x => x.ApprovedQuotationId,
                        principalTable: "ApprovedQuotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Farmers_FarmerId",
                        column: x => x.FarmerId,
                        principalTable: "Farmers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_SupplyRequests_SupplyRequestId",
                        column: x => x.SupplyRequestId,
                        principalTable: "SupplyRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedQuotations_SupplyRequestId_SourceQuotationId",
                table: "ApprovedQuotations",
                columns: new[] { "SupplyRequestId", "SourceQuotationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BuyerInquiries_CropListingId_Status",
                table: "BuyerInquiries",
                columns: new[] { "CropListingId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CropListings_CropName",
                table: "CropListings",
                column: "CropName");

            migrationBuilder.CreateIndex(
                name: "IX_CropListings_FarmerId",
                table: "CropListings",
                column: "FarmerId");

            migrationBuilder.CreateIndex(
                name: "IX_CropListings_Status_Region",
                table: "CropListings",
                columns: new[] { "Status", "Region" });

            migrationBuilder.CreateIndex(
                name: "IX_Farmers_Email",
                table: "Farmers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Farmers_Nic",
                table: "Farmers",
                column: "Nic",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Farmers_Region",
                table: "Farmers",
                column: "Region");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ApprovedQuotationId",
                table: "Orders",
                column: "ApprovedQuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_FarmerId_Status",
                table: "Orders",
                columns: new[] { "FarmerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderNumber",
                table: "Orders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_SupplyRequestId",
                table: "Orders",
                column: "SupplyRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyRequests_FarmerId_Status",
                table: "SupplyRequests",
                columns: new[] { "FarmerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplyRequests_ReferenceNumber",
                table: "SupplyRequests",
                column: "ReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyRequests_Region_Status",
                table: "SupplyRequests",
                columns: new[] { "Region", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BuyerInquiries");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "CropListings");

            migrationBuilder.DropTable(
                name: "ApprovedQuotations");

            migrationBuilder.DropTable(
                name: "SupplyRequests");

            migrationBuilder.DropTable(
                name: "Farmers");
        }
    }
}
