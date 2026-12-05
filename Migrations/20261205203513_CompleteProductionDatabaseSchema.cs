using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REAL_ESTATE_CLEAN.Migrations
{
    /// <inheritdoc />
    public partial class CompleteProductionDatabaseSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """ALTER TABLE "PropertyMedia" DROP COLUMN "IsCover";""");

            migrationBuilder.Sql(
                """ALTER TABLE "PropertyMedia" DROP COLUMN "Url";""");

            migrationBuilder.Sql("""
            ALTER TABLE CustomerLeads ADD COLUMN OwnerUserId INTEGER REFERENCES "Users"("Id");
            """);

            migrationBuilder.Sql("""
            ALTER TABLE Properties ADD COLUMN PropertyType TEXT NOT NULL DEFAULT 'Satılık';
            """);

            migrationBuilder.Sql("""
            ALTER TABLE Properties ADD COLUMN RoomCount TEXT NOT NULL DEFAULT '';
            """);

            migrationBuilder.Sql("""
            CREATE TABLE "PaymentOrders" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "OrderNumber" TEXT NOT NULL,
                "UserId" INTEGER NOT NULL,
                "OrderType" TEXT NOT NULL,
                "PlanCode" TEXT NOT NULL,
                "AmountMinor" INTEGER NOT NULL CHECK ("AmountMinor" > 0),
                "Currency" TEXT NOT NULL CHECK ("Currency" = 'TRY'),
                "Status" TEXT NOT NULL CHECK (
                    "Status" IN (
                        'Pending',
                        'Paid',
                        'Fulfilled',
                        'Failed',
                        'Expired',
                        'Refunded'
                    )
                ),
                "Provider" TEXT NULL,
                "ProviderTransactionId" TEXT NULL,
                "SubscriptionId" INTEGER NULL,
                "Quantity" INTEGER NOT NULL CHECK ("Quantity" > 0),
                "CreatedAt" TEXT NOT NULL,
                "ExpiresAt" TEXT NOT NULL,
                "PaidAt" TEXT NULL,
                "FulfilledAt" TEXT NULL
            );
            """);

            migrationBuilder.Sql("""
            CREATE TABLE "PropertyPublicationUsages" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "PropertyId" INTEGER NOT NULL,
                "PlanCode" TEXT NOT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            """);

            migrationBuilder.Sql("""
            CREATE TABLE PaymentCheckoutSessions (
                        Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        PaymentOrderId INTEGER NOT NULL,
                        UserId INTEGER NOT NULL,
                        Provider TEXT NOT NULL CHECK (Provider = 'Iyzico'),
                        ConversationId TEXT NOT NULL,
                        Token TEXT NULL,
                        Status TEXT NOT NULL CHECK (
                            Status IN (
                                'Initializing',
                                'Ready',
                                'Completed',
                                'Failed',
                                'Expired',
                                'ReviewRequired'
                            )
                        ),
                        CreatedAt TEXT NOT NULL,
                        ExpiresAt TEXT NOT NULL,
                        CompletedAt TEXT NULL,
                        LastVerifiedAt TEXT NULL,

                        FOREIGN KEY (PaymentOrderId)
                            REFERENCES PaymentOrders(Id)
                            ON DELETE RESTRICT,

                        FOREIGN KEY (UserId)
                            REFERENCES Users(Id)
                            ON DELETE RESTRICT
                    );
            """);

            migrationBuilder.Sql("""
            CREATE INDEX IX_CustomerLeads_OwnerUserId
            ON CustomerLeads(OwnerUserId);
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IX_PaymentCheckoutSessions_ActiveUser
                    ON PaymentCheckoutSessions(UserId)
                    WHERE Status IN (
                        'Initializing',
                        'Ready',
                        'ReviewRequired'
                    );
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IX_PaymentCheckoutSessions_ConversationId
                    ON PaymentCheckoutSessions(ConversationId);
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IX_PaymentCheckoutSessions_PaymentOrderId
                    ON PaymentCheckoutSessions(PaymentOrderId);
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IX_PaymentCheckoutSessions_Provider_Token
                    ON PaymentCheckoutSessions(Provider, Token);
            """);

            migrationBuilder.Sql("""
            CREATE INDEX IX_PaymentCheckoutSessions_UserId_CreatedAt
                    ON PaymentCheckoutSessions(UserId, CreatedAt);
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX "IX_PaymentOrders_OrderNumber"
            ON "PaymentOrders" ("OrderNumber");
            """);

            migrationBuilder.Sql("""
            CREATE UNIQUE INDEX "IX_PaymentOrders_Provider_ProviderTransactionId"
            ON "PaymentOrders" ("Provider", "ProviderTransactionId");
            """);

            migrationBuilder.Sql("""
            CREATE INDEX "IX_PaymentOrders_UserId_CreatedAt"
            ON "PaymentOrders" ("UserId", "CreatedAt");
            """);

            migrationBuilder.Sql("""
            CREATE INDEX "IX_PropertyPublicationUsages_UserId_CreatedAt"
            ON "PropertyPublicationUsages" ("UserId", "CreatedAt");
            """);

            migrationBuilder.Sql("""
            CREATE TRIGGER TR_PaymentCheckoutSessions_Owner_Insert
                    BEFORE INSERT ON PaymentCheckoutSessions
                    FOR EACH ROW
                    WHEN NOT EXISTS (
                        SELECT 1 FROM PaymentOrders
                        WHERE Id = NEW.PaymentOrderId
                          AND UserId = NEW.UserId
                    )
                    BEGIN
                        SELECT RAISE(
                            ABORT,
                            'CHECKOUT_OWNER_MISMATCH'
                        );
                    END;
            """);

            migrationBuilder.Sql("""
            CREATE TRIGGER TR_PaymentCheckoutSessions_Owner_Update
                    BEFORE UPDATE OF PaymentOrderId, UserId
                    ON PaymentCheckoutSessions
                    FOR EACH ROW
                    WHEN NOT EXISTS (
                        SELECT 1 FROM PaymentOrders
                        WHERE Id = NEW.PaymentOrderId
                          AND UserId = NEW.UserId
                    )
                    BEGIN
                        SELECT RAISE(
                            ABORT,
                            'CHECKOUT_OWNER_MISMATCH'
                        );
                    END;
            """);

            migrationBuilder.Sql("""
            CREATE TRIGGER TR_PaymentOrders_Owner_Update
                    BEFORE UPDATE OF UserId ON PaymentOrders
                    FOR EACH ROW
                    WHEN EXISTS (
                        SELECT 1 FROM PaymentCheckoutSessions
                        WHERE PaymentOrderId = OLD.Id
                          AND UserId != NEW.UserId
                    )
                    BEGIN
                        SELECT RAISE(
                            ABORT,
                            'PAYMENT_ORDER_OWNER_MISMATCH'
                        );
                    END;
            """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("Destructive schema rollback is disabled.");
        }
    }
}
