# Payment Webhook Handler API Documentation

## Overview
The Payment Webhook Handler provides secure endpoints for receiving and processing payment notifications from various payment gateways. It includes signature verification, idempotent processing, automatic retries, and comprehensive analytics.

## Architecture Features

### Security
- **Signature Verification**: Validates webhook authenticity using gateway-specific algorithms
- **Idempotent Processing**: Prevents duplicate payment confirmations
- **Distributed Locking**: Ensures single processing instance per webhook event

### Reliability
- **Automatic Retries**: Failed webhooks are queued for retry with exponential backoff
- **Error Handling**: Comprehensive error logging and status tracking
- **Timeout Protection**: Processing locks expire to prevent deadlocks

### Monitoring
- **Real-time Analytics**: Success rates, processing times, error tracking
- **Event History**: Complete audit trail of all webhook events
- **Performance Metrics**: Gateway-specific statistics and trends

## Webhook Endpoints

### 1. Gateway-Specific Endpoints

#### Razorpay Webhook
```http
POST /api/webhooks/payments/razorpay
Content-Type: application/json
X-Razorpay-Signature: sha256=<signature>

{
  "event": {
    "id": "event_xyz123",
    "event": "payment.captured"
  },
  "payload": {
    "payment": {
      "entity": {
        "id": "pay_123456789",
        "order_id": "order_987654321",
        "amount": 50000,
        "currency": "INR",
        "status": "captured"
      }
    }
  },
  "created_at": 1677594000
}
```

#### PayPal Webhook
```http
POST /api/webhooks/payments/paypal
Content-Type: application/json
PAYPAL-TRANSMISSION-SIG: <signature>

{
  "id": "WH-event123",
  "event_type": "PAYMENT.CAPTURE.COMPLETED",
  "resource": {
    "id": "capture123",
    "invoice_id": "invoice456",
    "amount": {
      "total": "500.00",
      "currency": "USD"
    },
    "state": "completed"
  },
  "create_time": "2023-03-01T10:30:00Z"
}
```

#### Stripe Webhook
```http
POST /api/webhooks/payments/stripe
Content-Type: application/json
Stripe-Signature: t=1677594000,v1=<signature>

{
  "id": "evt_123456",
  "type": "payment_intent.succeeded",
  "data": {
    "object": {
      "id": "pi_123456",
      "payment_intent": "pi_987654",
      "amount": 50000,
      "currency": "usd",
      "status": "succeeded"
    }
  },
  "created": 1677594000
}
```

#### Mock Gateway Webhook (Testing)
```http
POST /api/webhooks/payments/mock
Content-Type: application/json
X-Mock-Signature: <signature>

{
  "eventId": "mock_event_123",
  "eventType": "payment.success",
  "paymentIntentId": "intent_456",
  "transactionId": "txn_789",
  "status": "success",
  "amount": 500.00,
  "currency": "INR",
  "timestamp": "2023-03-01T10:30:00Z"
}
```

### 2. Generic Auto-Detection Endpoint
```http
POST /api/webhooks/payments/generic
Content-Type: application/json

{
  // Auto-detects gateway from headers and payload structure
}
```

### 3. Batch Processing Endpoint
```http
POST /api/webhooks/payments/batch
Content-Type: application/json
Authorization: Bearer <jwt-token>

{
  "webhooks": [
    {
      "eventId": "event1",
      "eventType": "payment.captured",
      "paymentIntentId": "intent1",
      // ... webhook data
    }
  ],
  "continueOnError": true,
  "enableParallelProcessing": false,
  "maxConcurrency": 5,
  "processingTimeout": "00:05:00"
}
```

**Response:**
```json
{
  "status": "completed",
  "summary": {
    "totalWebhooks": 10,
    "processedSuccessfully": 8,
    "failed": 2,
    "skipped": 0,
    "totalProcessingTime": "00:00:45.123",
    "results": [...],
    "errors": [...]
  },
  "message": "Processed 8 of 10 webhooks successfully"
}
```

## Management Endpoints

### Get Webhook Status
```http
GET /api/webhooks/payments/status/{eventId}
```

**Response:**
```json
{
  "eventId": "event_123",
  "eventType": "payment.captured",
  "paymentIntentId": "intent_456",
  "status": "Processed",
  "attemptCount": 1,
  "firstAttemptAt": "2023-03-01T10:30:00Z",
  "lastAttemptAt": "2023-03-01T10:30:01Z",
  "processedAt": "2023-03-01T10:30:01Z",
  "errorMessage": null,
  "processingNotes": "Payment success processed successfully"
}
```

### Get Failed Webhooks
```http
GET /api/webhooks/payments/failed?page=1&pageSize=20
```

**Response:**
```json
{
  "status": "success",
  "data": [
    {
      "eventId": "failed_event_123",
      "eventType": "payment.failed",
      "status": "Failed",
      "attemptCount": 3,
      "errorMessage": "Gateway timeout",
      "firstAttemptAt": "2023-03-01T10:30:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "count": 5
}
```

### Retry Failed Webhook
```http
POST /api/webhooks/payments/retry/{eventId}
```

**Response:**
```json
{
  "status": "success",
  "message": "Payment success processed successfully",
  "result": {
    "isSuccess": true,
    "eventId": "event_123",
    "eventType": "payment.captured",
    "processingStatus": "Processed"
  }
}
```

### Get Analytics
```http
GET /api/webhooks/payments/analytics?societyId={guid}&fromDate=2023-03-01&toDate=2023-03-31
```

**Response:**
```json
{
  "status": "success",
  "analytics": {
    "fromDate": "2023-03-01T00:00:00Z",
    "toDate": "2023-03-31T23:59:59Z",
    "totalWebhooks": 1500,
    "successfulWebhooks": 1485,
    "failedWebhooks": 15,
    "duplicateWebhooks": 25,
    "successRate": 99.0,
    "webhooksByGateway": {
      "Razorpay": 800,
      "PayPal": 400,
      "Stripe": 300
    },
    "webhooksByEventType": {
      "payment.captured": 1200,
      "payment.failed": 200,
      "refund.processed": 100
    },
    "gatewayStats": {
      "Razorpay": {
        "gatewayName": "Razorpay",
        "totalEvents": 800,
        "successfulEvents": 795,
        "failedEvents": 5,
        "successRate": 99.38,
        "averageProcessingTime": 125.5,
        "lastWebhookReceived": "2023-03-31T15:30:00Z"
      }
    },
    "dailyStats": [...],
    "recentFailures": [...]
  }
}
```

### Health Check
```http
GET /api/webhooks/payments/health
```

**Response:**
```json
{
  "status": "healthy",
  "service": "PaymentWebhookController",
  "timestamp": "2023-03-01T10:30:00Z",
  "version": "1.0.0"
}
```

## Webhook Processing Flow

### 1. Webhook Reception
1. **Receive webhook** at gateway-specific endpoint
2. **Parse payload** according to gateway format
3. **Extract headers** for signature verification

### 2. Security Validation
1. **Idempotency Check**: Verify event hasn't been processed
2. **Signature Verification**: Validate webhook authenticity
3. **Processing Lock**: Acquire distributed lock for event

### 3. Event Processing
1. **Type Detection**: Identify payment event type
2. **Payment Update**: Update payment status in database
3. **Bill Integration**: Automatically update associated bills
4. **Status History**: Log payment status changes

### 4. Retry Mechanism
1. **Failed Events**: Queue for automatic retry
2. **Exponential Backoff**: Increasing delay between attempts
3. **Max Attempts**: Configurable retry limit per gateway
4. **Manual Retry**: Admin interface for failed events

## Gateway Configuration

### Webhook Configuration Entity
```csharp
public class WebhookConfiguration
{
    public Guid ConfigurationId { get; set; }
    public Guid SocietyId { get; set; }
    public string GatewayName { get; set; }
    public bool IsEnabled { get; set; }
    public string SignatureHeader { get; set; }
    public string SignatureAlgorithm { get; set; }
    public string WebhookSecret { get; set; }
    public int MaxRetryAttempts { get; set; }
    public int RetryDelayMinutes { get; set; }
    public bool RequireSignatureVerification { get; set; }
    public bool EnableIdempotencyCheck { get; set; }
    // ... additional properties
}
```

### Configuration Example
```json
{
  "gatewayName": "Razorpay",
  "isEnabled": true,
  "signatureHeader": "X-Razorpay-Signature",
  "signatureAlgorithm": "HMAC-SHA256",
  "webhookSecret": "your-webhook-secret",
  "maxRetryAttempts": 3,
  "retryDelayMinutes": 5,
  "requireSignatureVerification": true,
  "enableIdempotencyCheck": true,
  "idempotencyWindowHours": 24
}
```

## Error Handling

### Common Error Scenarios

#### Invalid Signature
```json
{
  "status": "error",
  "message": "Webhook signature verification failed"
}
```

#### Duplicate Event
```json
{
  "status": "success",
  "message": "Event already processed successfully"
}
```

#### Processing Lock Failure
```json
{
  "status": "error",
  "message": "Could not acquire processing lock - event may be processing concurrently"
}
```

#### Gateway Timeout
```json
{
  "status": "error",
  "message": "Internal processing error"
}
```

## Security Considerations

### Signature Verification
- **Razorpay**: HMAC-SHA256 with webhook secret
- **PayPal**: RSA signature verification with PayPal public key
- **Stripe**: HMAC-SHA256 with timestamp validation
- **Mock**: HMAC-SHA256 for testing purposes

### Best Practices
1. **Always verify signatures** in production environments
2. **Use HTTPS** for all webhook endpoints
3. **Implement rate limiting** to prevent abuse
4. **Monitor webhook activity** for suspicious patterns
5. **Rotate webhook secrets** regularly
6. **Log all webhook events** for audit purposes

## Monitoring and Analytics

### Key Metrics
- **Success Rate**: Percentage of successfully processed webhooks
- **Processing Time**: Average time to process webhooks
- **Error Rate**: Frequency of webhook failures
- **Retry Rate**: Percentage of webhooks requiring retries
- **Gateway Performance**: Per-gateway statistics and trends

### Alerting
- **High Failure Rate**: Alert when failure rate exceeds threshold
- **Processing Delays**: Alert for unusual processing times
- **Retry Queue Buildup**: Alert when retry queue grows too large
- **Signature Failures**: Alert for potential security issues

## Configuration Settings

### appsettings.json
```json
{
  "WebhookProcessing": {
    "RetryIntervalMinutes": 5,
    "CleanupIntervalHours": 24,
    "RetentionDays": 90
  }
}
```

### Environment Variables
- `WEBHOOK_RETRY_INTERVAL`: Override retry processing interval
- `WEBHOOK_CLEANUP_INTERVAL`: Override cleanup interval
- `WEBHOOK_RETENTION_DAYS`: Override log retention period

## Testing

### Mock Gateway Testing
Use the mock gateway endpoint for development and testing:

```bash
curl -X POST http://localhost:5000/api/webhooks/payments/mock \
  -H "Content-Type: application/json" \
  -H "X-Mock-Signature: computed-signature" \
  -d '{
    "eventId": "test_event_123",
    "eventType": "payment.success",
    "paymentIntentId": "test_intent_456",
    "transactionId": "test_txn_789",
    "status": "success",
    "amount": 100.00,
    "currency": "INR",
    "timestamp": "'$(date -u +%Y-%m-%dT%H:%M:%SZ)'"
  }'
```

### Integration Testing
1. Create test payment intents
2. Simulate webhook events for each gateway
3. Verify payment status updates
4. Test retry mechanisms
5. Validate analytics data

This webhook system provides a robust foundation for handling payment confirmations with enterprise-grade security, reliability, and monitoring capabilities.