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
