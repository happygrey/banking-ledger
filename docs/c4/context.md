# Level 1 — System Context

Who and what talks to the ledger. Per the BRD's scope section, payment processing, authentication,
card issuing, FX, AML/KYC, and fraud detection are all **explicitly out of scope** — shown here as
external systems the ledger does not integrate with, to make the boundary explicit rather than
implicit.

```mermaid
C4Context
    title System Context — Banking Ledger

    Person(consumer, "API Consumer", "A banking service, payment service, or operator — anything that creates accounts, posts transactions, or reads balances/history")

    System(ledger, "Banking Ledger", "Records double-entry financial transactions; the source of truth for account balances. Does not move money.")

    System_Ext(payments, "Payment Gateway", "Out of scope — moves real money; the ledger only records the resulting events")
    System_Ext(auth, "Auth Provider", "Out of scope — this API has no authentication of its own")
    System_Ext(cards, "Card Issuer", "Out of scope")
    System_Ext(fx, "FX / Exchange", "Out of scope — no currency conversion; cross-currency transfers are rejected")
    System_Ext(compliance, "AML / KYC / Fraud Detection", "Out of scope")
    System_Ext(consumers, "Event Consumers", "Future — analytics, notifications, downstream ledgers, etc., via the outbox")

    Rel(consumer, ledger, "Creates accounts, posts deposits/withdrawals/transfers/reversals, reads balances & history", "HTTPS/JSON")
    Rel(ledger, consumers, "Publishes domain events (TransactionPosted, FundsDeposited, ...)", "Outbox pattern — currently logs only")

    UpdateRelStyle(consumer, ledger, $offsetY="-10")
```
