# Payment Intent API Documentation

## Overview

The Payment Intent API enables residents to make online payments for their society bills using various payment methods including UPI, Credit/Debit Cards, Net Banking, and Digital Wallets. The system integrates with multiple payment gateways and automatically updates bill status upon successful payment.

## Features

- **Multi-Gateway Support**: Supports multiple payment gateways (Razorpay, PayU, etc.)
- **Multiple Payment Methods**: UPI, Cards, Net Banking, Digital Wallets
- **Real-time Status Updates**: Automatic bill status updates on payment completion
- **Security**: Webhook signature verification and secure payment processing
- **Payment Verification**: Manual payment verification with gateway
- **Refund Management**: Admin can process refunds through the system
- **Analytics**: Comprehensive payment analytics for administrators
- **QR Code Generation**: UPI QR codes for easy payments
- **Deep Links**: UPI deep links for mobile app integration

## Authentication

All endpoints require valid JWT token except:
- Payment callback endpoint (webhook)
- Payment success/failure pages
- Gateway connectivity test (SuperAdmin only)

## Endpoints

### 1. Create Payment Intent

Create a new payment intent for bill payment.

**Endpoint**: `POST /api/payment/checkout`
**Authorization**: `[SocietyUser]`

#### Request Body

```json
{
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 2500.00,
  "paymentMethod": "UPI",
  "currency": "INR",
  "description": "Maintenance bill payment",
  "upiId": "user@paytm",
  "bankCode": "SBIN",
  "saveCard": true,
  "customerName": "John Doe",
  "customerEmail": "john@example.com",
  "customerPhone": "9876543210",
  "metadata": {
    "source": "mobile_app",
    "version": "1.0"
  },
  "successUrl": "https://app.society.com/payment/success",
  "failureUrl": "https://app.society.com/payment/failure",
  "cancelUrl": "https://app.society.com/payment/cancel"
}
```

#### Response

```json
{
  "isSuccess": true,
  "errorMessage": null,
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "gatewayTransactionId": "TXN_20241201123456_789012",
  "amount": 2500.00,
  "currency": "INR",
  "status": "Pending",
  "redirectUrl": "https://checkout.razorpay.com/v1/checkout?order_id=order_xyz",
  "qrCode": "iVBORw0KGgoAAAANSUhEUgAAABgAAAAY...",
  "expiryTime": "2024-12-01T13:30:00Z",
  "paymentMethodResponse": {
    "paymentMethod": "UPI",
    "upiResponse": {
      "upiDeepLink": "upi://pay?pa=merchant@paytm&pn=Society&am=2500&cu=INR&tn=Bill Payment&tr=TXN_123",
      "upiQrCode": "iVBORw0KGgoAAAANSUhEUgAAABgAAAAY...",
      "upiIntentUrl": "https://checkout.razorpay.com/v1/checkout?order_id=order_xyz",
      "paymentAddress": "merchant@paytm",
      "supportedApps": ["GPay", "PhonePe", "Paytm", "BHIM", "Amazon Pay"]
    }
  },
  "additionalData": {
    "session_timeout": "30",
    "retry_allowed": "true"
  }
}
```

### 2. Get Payment Status

Get current status of a payment intent.

**Endpoint**: `GET /api/payment/{paymentIntentId}/status`
**Authorization**: `[SocietyUser]`

#### Response

```json
{
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "gatewayTransactionId": "TXN_20241201123456_789012",
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 2500.00,
  "currency": "INR",
  "status": "Success",
  "paymentMethod": "UPI",
  "createdAt": "2024-12-01T12:00:00Z",
  "completedAt": "2024-12-01T12:05:00Z",
  "failureReason": null,
  "gatewayResponse": "{\"status\": \"captured\", \"amount\": 250000}",
  "customer": {
    "name": "John Doe",
    "email": "john@example.com",
    "phone": "9876543210"
  }
}
```

### 3. Payment Gateway Callback

Handle payment status updates from gateway (webhook).

**Endpoint**: `POST /api/payment/callback`
**Authorization**: `[AllowAnonymous]` (Signature Verified)

#### Request Body

```json
{
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "gatewayTransactionId": "TXN_20241201123456_789012",
  "status": "Success",
  "amount": 2500.00,
  "gatewayResponse": "{\"payment_id\": \"pay_xyz\", \"status\": \"captured\"}",
  "signature": "a7b8c9d0e1f2g3h4i5j6k7l8m9n0o1p2",
  "additionalData": {
    "payment_method": "upi",
    "upi_transaction_id": "123456789012"
  }
}
```

#### Response

```json
{
  "message": "Callback processed successfully"
}
```

### 4. Verify Payment

Manually verify payment status with gateway.

**Endpoint**: `POST /api/payment/{paymentIntentId}/verify?gatewayTransactionId={transactionId}`
**Authorization**: `[SocietyUser]`

#### Response

```json
{
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "gatewayTransactionId": "TXN_20241201123456_789012",
  "isVerified": true,
  "status": "Success",
  "amount": 2500.00,
  "paymentDate": "2024-12-01T12:05:00Z",
  "verificationMessage": "Payment verified successfully",
  "gatewayData": {
    "gateway_status": "captured",
    "gateway_amount": 250000,
    "gateway_currency": "INR"
  }
}
```

### 5. Get Available Payment Methods

Get payment methods available for a society.

**Endpoint**: `GET /api/payment/methods?societyId={societyId}`
**Authorization**: `[SocietyUser]`

#### Response

```json
{
  "availableMethods": [
    {
      "method": "UPI",
      "displayName": "UPI",
      "description": "Pay using UPI apps like GPay, PhonePe, Paytm",
      "iconUrl": "/icons/upi.png",
      "isEnabled": true,
      "minAmount": 1.00,
      "maxAmount": 100000.00,
      "supportedCurrencies": ["INR"],
      "methodSpecificData": {
        "supported_apps": ["GPay", "PhonePe", "Paytm", "BHIM"]
      }
    },
    {
      "method": "Card",
      "displayName": "Credit/Debit Card",
      "description": "Pay using Visa, Mastercard, RuPay cards",
      "iconUrl": "/icons/card.png",
      "isEnabled": true,
      "minAmount": 1.00,
      "maxAmount": 100000.00,
      "supportedCurrencies": ["INR"],
      "methodSpecificData": {
        "supported_networks": ["Visa", "Mastercard", "RuPay"]
      }
    }
  ],
  "gatewayInfo": {
    "gatewayName": "Razorpay",
    "gatewayVersion": "v1",
    "isTestMode": false,
    "supportedCurrencies": ["INR"],
    "limits": {
      "minAmount": 1.00,
      "maxAmount": 100000.00,
      "dailyLimit": 500000.00,
      "monthlyLimit": 15000000.00,
      "maxTransactionsPerDay": 50
    }
  }
}
```

### 6. Get User Payments

Get payment history for the current user.

**Endpoint**: `GET /api/payment/my-payments?page=1&pageSize=20`
**Authorization**: `[SocietyUser]`

#### Response

```json
[
  {
    "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
    "gatewayTransactionId": "TXN_20241201123456_789012",
    "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "amount": 2500.00,
    "currency": "INR",
    "status": "Success",
    "paymentMethod": "UPI",
    "createdAt": "2024-12-01T12:00:00Z",
    "completedAt": "2024-12-01T12:05:00Z",
    "failureReason": null,
    "customer": {
      "name": "John Doe",
      "email": "john@example.com",
      "phone": "9876543210"
    }
  }
]
```

### 7. Process Refund (Admin)

Process a refund for a successful payment.

**Endpoint**: `POST /api/payment/refund`
**Authorization**: `[AdminRoles]`

#### Request Body

```json
{
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "refundAmount": 2500.00,
  "refundReason": "Billing error",
  "notes": "Full refund due to incorrect amount",
  "isPartialRefund": false
}
```

#### Response

```json
{
  "isSuccess": true,
  "errorMessage": null,
  "refundId": "REF_20241201_xyz123",
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "refundAmount": 2500.00,
  "status": "Success",
  "refundDate": "2024-12-01T14:30:00Z",
  "gatewayRefundId": "rfnd_abc123xyz"
}
```

### 8. Get Payment Analytics (Admin)

Get payment analytics for a society.

**Endpoint**: `GET /api/payment/analytics?societyId={id}&fromDate={date}&toDate={date}`
**Authorization**: `[AdminRoles]`

#### Response

```json
{
  "fromDate": "2024-11-01T00:00:00Z",
  "toDate": "2024-11-30T23:59:59Z",
  "totalTransactions": 245,
  "totalAmount": 612500.00,
  "successfulTransactions": 230,
  "failedTransactions": 15,
  "successRate": 93.88,
  "methodStats": {
    "UPI": {
      "method": "UPI",
      "transactionCount": 150,
      "totalAmount": 375000.00,
      "successRate": 95.33,
      "averageAmount": 2500.00
    },
    "Card": {
      "method": "Card",
      "transactionCount": 70,
      "totalAmount": 175000.00,
      "successRate": 92.86,
      "averageAmount": 2500.00
    }
  },
  "dailyStats": [
    {
      "date": "2024-11-01T00:00:00Z",
      "transactionCount": 12,
      "totalAmount": 30000.00,
      "successfulCount": 11,
      "failedCount": 1,
      "successRate": 91.67
    }
  ]
}
```

### 9. Payment Success Page

Display payment success information.

**Endpoint**: `GET /api/payment/{paymentIntentId}/success`
**Authorization**: `[AllowAnonymous]`

#### Response

```json
{
  "message": "Payment completed successfully",
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "status": "Success",
  "amount": 2500.00,
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### 10. Payment Failure Page

Display payment failure information.

**Endpoint**: `GET /api/payment/{paymentIntentId}/failure`
**Authorization**: `[AllowAnonymous]`

#### Response

```json
{
  "message": "Payment failed",
  "paymentIntentId": "PI_20241201_a1b2c3d4e5f6",
  "status": "Failed",
  "failureReason": "Insufficient funds",
  "amount": 2500.00,
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### 11. Cancel Payment

Cancel a pending payment intent.

**Endpoint**: `POST /api/payment/{paymentIntentId}/cancel`
**Authorization**: `[SocietyUser]`

#### Response

```json
{
  "message": "Payment cancelled successfully"
}
```

### 12. Test Gateway Connectivity (SuperAdmin)

Test payment gateway connectivity.

**Endpoint**: `GET /api/payment/test-gateway`
**Authorization**: `[SuperAdminOnly]`

#### Response

```json
{
  "message": "Gateway connectivity test completed",
  "timestamp": "2024-12-01T15:00:00Z",
  "status": "Available"
}
```

## Payment Methods

### UPI Payments

For UPI payments, the response includes:
- **Deep Link**: Direct link to open UPI apps
- **QR Code**: Base64 encoded QR code image
- **Intent URL**: Redirect URL for web browsers
- **Supported Apps**: List of supported UPI applications

### Card Payments

For card payments:
- **Redirect URL**: Gateway hosted checkout page
- **Session ID**: Payment session identifier
- **Supported Networks**: Visa, Mastercard, RuPay, etc.
- **Save Card**: Option to save card for future payments

### Net Banking

For net banking:
- **Redirect URL**: Bank-specific login page
- **Bank Code**: Selected bank identifier
- **Available Banks**: List of supported banks with popularity flags

### Digital Wallets

For wallet payments:
- **Redirect URL**: Wallet-specific payment page
- **Wallet Type**: Selected wallet provider
- **Supported Wallets**: List of available wallet options

## Payment Status Flow

```
Created → Pending → Processing → Success/Failed
                              ↗
                   Cancelled ↗
```

1. **Created**: Payment intent created, awaiting user action
2. **Pending**: User initiated payment, processing with gateway
3. **Processing**: Gateway is processing the payment
4. **Success**: Payment completed successfully
5. **Failed**: Payment failed due to various reasons
6. **Cancelled**: Payment cancelled by user or system

## Integration with Bill Status

When a payment is successful:
1. Payment status changes to "Success"
2. Bill status automatically updates to "Paid"
3. Bill payment history is updated
4. User receives payment confirmation
5. Admin receives payment notification

## Error Handling

All endpoints return appropriate HTTP status codes:

- `200 OK`: Successful operation
- `400 Bad Request`: Invalid request data
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Access denied
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Server error

Error responses include descriptive messages:

```json
{
  "isSuccess": false,
  "errorMessage": "Bill not found or access denied"
}
```

## Security Considerations

1. **Signature Verification**: All webhooks are signature verified
2. **HTTPS Only**: All payment communication over HTTPS
3. **Token Expiry**: Payment intents expire after 30 minutes
4. **Access Control**: User can only access their own payments
5. **Audit Trail**: All payment activities are logged
6. **Data Encryption**: Sensitive gateway data is encrypted

## Configuration

Payment gateway configuration is stored per society:

```json
{
  "gatewayName": "Razorpay",
  "isEnabled": true,
  "isTestMode": false,
  "merchantId": "rzp_test_xyz123",
  "apiKey": "encrypted_key",
  "secretKey": "encrypted_secret",
  "webhookSecret": "encrypted_webhook_secret",
  "supportsUpi": true,
  "supportsCards": true,
  "supportsNetBanking": true,
  "supportsWallets": true,
  "minAmount": 1.00,
  "maxAmount": 100000.00,
  "dailyLimit": 500000.00,
  "callbackUrl": "https://api.society.com/api/payment/callback",
  "webhookUrl": "https://api.society.com/api/payment/webhook"
}
```

## Testing

Use the mock gateway service for testing:
- 85% success rate simulation
- Various payment method responses
- Webhook callback simulation
- Signature verification testing

## Production Deployment

For production:
1. Replace `MockPaymentGatewayService` with actual gateway service (e.g., `RazorpayGatewayService`)
2. Configure proper gateway credentials
3. Set up webhook URLs with gateway
4. Enable production mode in configuration
5. Set up monitoring and alerting
6. Configure backup payment methods

## Rate Limiting

Consider implementing rate limiting for:
- Payment intent creation: 10 per minute per user
- Payment verification: 5 per minute per user
- Callback processing: No limit (legitimate gateway callbacks)

## Monitoring

Monitor the following metrics:
- Payment success rates by method
- Gateway response times
- Failed payment reasons
- Webhook delivery success
- Daily/monthly transaction volumes
- Revenue trends by society