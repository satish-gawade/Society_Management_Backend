# Ticket ID Generator Service

## Overview

The Ticket ID Generator Service provides a centralized, collision-safe mechanism for generating unique ticket identifiers across all modules in the Society Management system. It ensures traceability, prevents duplicates, and supports multiple ID formats.

## Features

### Key Capabilities
- **Collision-Safe**: Database-backed sequences with optimistic concurrency control
- **Thread-Safe**: Semaphore-based synchronization for concurrent requests
- **Multi-Format**: Sequential, UUID, Alphanumeric, Timestamp, and Short formats
- **Society-Scoped**: Optional per-society sequence isolation
- **Audit Logging**: Complete generation history with hash-based collision detection
- **Configurable**: Module-specific settings for prefix, padding, and format
- **Batch Generation**: Reserve multiple IDs atomically

### Supported Modules
| Module | Prefix | Description | Example ID |
|--------|--------|-------------|------------|
| Complaints | CMP | Complaint tickets | CMP-202501-0001 |
| Expenses | EXP | Expense records | EXP-202501-00001 |
| Payments | PAY | Payment transactions | PAY-202501-000001 |
| Receipts | RCP | Payment receipts | RCP-202501-000001 |
| Bills | BIL | Maintenance bills | BIL-202501-00001 |
| Tickets | TKT | Support tickets | TKT-202501-0001 |
| Requests | REQ | Service requests | REQ-202501-0001 |
| Visitors | VIS | Visitor passes | VIS-202501-00001 |

### ID Formats

#### 1. Sequential (Default)
Most common format with predictable, sortable IDs.
```
{PREFIX}-{YYYYMM}-{SEQUENCE}
Example: CMP-202501-0001, CMP-202501-0002
```

#### 2. UUID-Based
For cases requiring non-sequential, globally unique IDs.
```
{PREFIX}-{8-CHAR}-{4-CHAR}
Example: CMP-A1B2C3D4-E5F6
```

#### 3. Alphanumeric
Human-readable with higher entropy than sequential.
```
{PREFIX}-{YYYYMM}-{ALPHANUMERIC}
Example: CMP-202501-ABCD
```

#### 4. Timestamp
For time-critical tracking with microsecond precision.
```
{PREFIX}-{YYYYMMDDHHmmss}-{RANDOM}
Example: CMP-20250115143022-A2B
```

#### 5. Short
Compact format for display purposes.
```
{PREFIX}-{6-CHAR}
Example: CMP-A1B2C3
```

---

## Usage

### Basic Usage in Services

```csharp
public class MyService
{
    private readonly ITicketIdGeneratorService _ticketIdGenerator;

    public MyService(ITicketIdGeneratorService ticketIdGenerator)
    {
        _ticketIdGenerator = ticketIdGenerator;
    }

    public async Task CreateItemAsync()
    {
        // Simple generation
        var result = await _ticketIdGenerator.GenerateAsync("CMP", societyId, userId);
        
        if (result.Success)
        {
            var ticketNumber = result.TicketId; // "CMP-202501-0001"
        }
    }
}
```

### Advanced Usage with Options

```csharp
var result = await _ticketIdGenerator.GenerateAsync(new TicketIdOptions
{
    ModulePrefix = "CMP",
    SocietyId = societyId,
    EntityId = complaintId,
    EntityType = "Complaint",
    UserId = currentUserId,
    Format = TicketIdFormat.Sequential,
    SequencePadding = 4,
    CustomPrefix = "GVS"  // Society code prefix
});

// Result: "GVS-CMP-202501-0001"
```

### Batch Generation

```csharp
// Reserve 10 sequential IDs at once
var results = await _ticketIdGenerator.GenerateBatchAsync(
    new TicketIdOptions { ModulePrefix = "BIL", SocietyId = societyId },
    count: 10
);

foreach (var result in results.Where(r => r.Success))
{
    Console.WriteLine(result.TicketId);
}
```

### Check for Existing ID

```csharp
var exists = await _ticketIdGenerator.ExistsAsync("CMP-202501-0001", "CMP");
```

### Peek Next Sequence

```csharp
var nextSequence = await _ticketIdGenerator.PeekNextSequenceAsync("CMP", societyId);
Console.WriteLine($"Next complaint will be: CMP-202501-{nextSequence:D4}");
```

### Get Statistics

```csharp
var stats = await _ticketIdGenerator.GetStatisticsAsync("CMP", societyId);
Console.WriteLine($"Total generated: {stats.TotalGenerated}");
Console.WriteLine($"Current sequence: {stats.CurrentSequence}");
```

---

## Configuration

### appsettings.json

```json
{
  "TicketIdSettings": {
    "DefaultFormat": "Sequential",
    "IncludeSocietyPrefix": false,
    "MaxRetryAttempts": 5,
    "EnableAuditLogging": true,
    "SequencePadding": 4,
    "MonthlyReset": true,
    "Modules": {
      "CMP": {
        "Prefix": "CMP",
        "Description": "Complaints",
        "SequencePadding": 4,
        "SocietyScoped": true
      },
      "EXP": {
        "Prefix": "EXP",
        "Description": "Expenses",
        "SequencePadding": 5,
        "SocietyScoped": true
      },
      "PAY": {
        "Prefix": "PAY",
        "Description": "Payments",
        "SequencePadding": 6,
        "SocietyScoped": true
      }
    }
  }
}
```

### Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `DefaultFormat` | string | "Sequential" | Default ID format |
| `IncludeSocietyPrefix` | bool | false | Prepend society code to IDs |
| `MaxRetryAttempts` | int | 5 | Max collision resolution retries |
| `EnableAuditLogging` | bool | true | Log all generated IDs |
| `SequencePadding` | int | 4 | Default sequence number padding |
| `MonthlyReset` | bool | true | Reset sequence monthly |

### Module Configuration

| Option | Type | Description |
|--------|------|-------------|
| `Prefix` | string | Module prefix (e.g., "CMP") |
| `Description` | string | Human-readable name |
| `SequencePadding` | int | Sequence padding for this module |
| `FormatOverride` | string | Override default format |
| `SocietyScoped` | bool | Use per-society sequences |

---

## API Reference

### ITicketIdGeneratorService Interface

```csharp
public interface ITicketIdGeneratorService
{
    /// <summary>
    /// Generates a unique, collision-safe ticket ID
    /// </summary>
    Task<TicketIdResult> GenerateAsync(TicketIdOptions options);

    /// <summary>
    /// Generates a unique ticket ID with default options for a module
    /// </summary>
    Task<TicketIdResult> GenerateAsync(string modulePrefix, Guid? societyId = null, Guid? userId = null);

    /// <summary>
    /// Validates if a ticket ID already exists
    /// </summary>
    Task<bool> ExistsAsync(string ticketId, string modulePrefix);

    /// <summary>
    /// Gets the next sequence number without generating an ID
    /// </summary>
    Task<long> PeekNextSequenceAsync(string modulePrefix, Guid? societyId = null);

    /// <summary>
    /// Reserves a batch of sequential IDs
    /// </summary>
    Task<List<TicketIdResult>> GenerateBatchAsync(TicketIdOptions options, int count);

    /// <summary>
    /// Gets generation statistics for a module
    /// </summary>
    Task<TicketGenerationStats> GetStatisticsAsync(string modulePrefix, Guid? societyId = null);
}
```

### TicketIdOptions

```csharp
public class TicketIdOptions
{
    public string ModulePrefix { get; set; }      // Required: Module prefix
    public Guid? SocietyId { get; set; }          // Society for scoped sequences
    public Guid? EntityId { get; set; }           // Entity ID to link
    public string? EntityType { get; set; }       // Entity type name
    public Guid? UserId { get; set; }             // User generating the ID
    public TicketIdFormat? Format { get; set; }   // Override format
    public int? SequencePadding { get; set; }     // Override padding
    public string? CustomPrefix { get; set; }     // Custom prefix to prepend
}
```

### TicketIdResult

```csharp
public class TicketIdResult
{
    public bool Success { get; set; }             // Generation success
    public string TicketId { get; set; }          // The generated ID
    public string? ErrorMessage { get; set; }     // Error if failed
    public TicketIdFormat Format { get; set; }    // Format used
    public long? SequenceNumber { get; set; }     // Sequence (for sequential)
    public int RetryAttempts { get; set; }        // Retries made
}
```

### TicketGenerationStats

```csharp
public class TicketGenerationStats
{
    public string ModulePrefix { get; set; }
    public Guid? SocietyId { get; set; }
    public long TotalGenerated { get; set; }
    public long CurrentSequence { get; set; }
    public DateTime? LastGeneratedAt { get; set; }
    public string CurrentPeriod { get; set; }
    public Dictionary<string, long> ByPeriod { get; set; }
}
```

---

## Database Schema

### TicketSequences Table
Stores sequence counters for each module/society/period combination.

```sql
CREATE TABLE TicketSequences (
    SequenceId UNIQUEIDENTIFIER PRIMARY KEY,
    SocietyId UNIQUEIDENTIFIER NULL,
    ModulePrefix NVARCHAR(20) NOT NULL,
    PeriodKey NVARCHAR(6) NOT NULL,
    CurrentSequence BIGINT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION,
    LastUpdatedAt DATETIME2 NOT NULL,
    TotalGenerated BIGINT NOT NULL DEFAULT 0,
    CONSTRAINT FK_TicketSequences_Society 
        FOREIGN KEY (SocietyId) REFERENCES Societies(SocietyId)
);

CREATE UNIQUE INDEX IX_TicketSequence_Module_Society_Period 
    ON TicketSequences(ModulePrefix, SocietyId, PeriodKey);
```

### TicketIdLogs Table
Audit log for all generated IDs with collision detection.

```sql
CREATE TABLE TicketIdLogs (
    LogId UNIQUEIDENTIFIER PRIMARY KEY,
    TicketId NVARCHAR(100) NOT NULL,
    ModulePrefix NVARCHAR(20) NOT NULL,
    SocietyId UNIQUEIDENTIFIER NULL,
    EntityId UNIQUEIDENTIFIER NULL,
    EntityType NVARCHAR(50) NULL,
    GenerationMethod NVARCHAR(30) NOT NULL,
    GeneratedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    GeneratedBy UNIQUEIDENTIFIER NULL,
    IdHash NVARCHAR(64) NULL
);

CREATE UNIQUE INDEX IX_TicketIdLog_Hash_Module 
    ON TicketIdLogs(IdHash, ModulePrefix) 
    WHERE IdHash IS NOT NULL;
```

---

## Collision Prevention

The service uses multiple layers to prevent ID collisions:

### 1. Database-Backed Sequences
Sequences are stored in the database with optimistic concurrency control using `RowVersion`. Concurrent requests are serialized at the database level.

### 2. Semaphore Synchronization
A static semaphore ensures only one thread can increment a sequence at a time within the same application instance.

### 3. Hash-Based Collision Detection
Generated IDs are hashed and stored in the audit log. Before returning an ID, the service checks if the hash already exists.

### 4. Automatic Retry
If a collision is detected, the service automatically retries with a new ID up to `MaxRetryAttempts` times.

### 5. Period-Based Reset
Monthly period keys (YYYYMM) ensure sequences reset, reducing the risk of overflow and maintaining reasonable ID lengths.

---

## Integration Examples

### ComplaintService Integration

```csharp
public async Task<CreateComplaintResponseDto> CreateComplaintAsync(
    Guid societyId, CreateComplaintWithAttachmentsDto dto, Guid userId)
{
    // Generate complaint number
    var ticketResult = await _ticketIdGenerator.GenerateAsync(new TicketIdOptions
    {
        ModulePrefix = "CMP",
        SocietyId = societyId,
        EntityType = "Complaint",
        UserId = userId
    });

    if (!ticketResult.Success)
    {
        return new CreateComplaintResponseDto
        {
            Success = false,
            Message = $"Failed to generate complaint number: {ticketResult.ErrorMessage}"
        };
    }

    var complaint = new Complaint
    {
        ComplaintId = Guid.NewGuid(),
        ComplaintNumber = ticketResult.TicketId,  // "CMP-202501-0001"
        // ... other properties
    };

    // Save complaint
}
```

### ExpenseService Integration

```csharp
public async Task<ExpenseResponseDto> CreateExpenseAsync(
    Guid societyId, CreateExpenseDto dto, Guid userId)
{
    var ticketResult = await _ticketIdGenerator.GenerateAsync("EXP", societyId, userId);

    var expense = new Expense
    {
        ExpenseId = Guid.NewGuid(),
        ExpenseNumber = ticketResult.TicketId,  // "EXP-202501-00001"
        // ...
    };
}
```

### BillGenerationService Integration

```csharp
public async Task<List<Bill>> GenerateBillsAsync(Guid societyId, int count)
{
    // Generate all bill numbers at once
    var ticketResults = await _ticketIdGenerator.GenerateBatchAsync(
        new TicketIdOptions { ModulePrefix = "BIL", SocietyId = societyId },
        count
    );

    var bills = new List<Bill>();
    for (int i = 0; i < count; i++)
    {
        if (ticketResults[i].Success)
        {
            bills.Add(new Bill
            {
                BillNumber = ticketResults[i].TicketId  // "BIL-202501-00001"
            });
        }
    }

    return bills;
}
```

---

## Best Practices

1. **Use Society Scoping for Multi-Tenant Data**
   - Enables per-society sequence isolation
   - Prevents cross-tenant ID leakage

2. **Choose Appropriate Format**
   - Sequential: Most use cases, human-readable
   - UUID: High-security, non-guessable requirements
   - Short: Display in limited space (QR codes, labels)

3. **Enable Audit Logging in Production**
   - Provides traceability for compliance
   - Enables collision detection and debugging

4. **Use Batch Generation for Bulk Operations**
   - More efficient than individual calls
   - Maintains sequence atomicity

5. **Handle Failures Gracefully**
   - Check `result.Success` before using ID
   - Log and alert on repeated failures

---

## Error Handling

```csharp
var result = await _ticketIdGenerator.GenerateAsync("CMP", societyId);

if (!result.Success)
{
    _logger.LogError("Failed to generate ticket ID: {Error}, Retries: {Retries}", 
        result.ErrorMessage, result.RetryAttempts);
    
    // Fallback or throw
    throw new InvalidOperationException($"Could not generate ticket ID: {result.ErrorMessage}");
}
```

---

## Performance Considerations

1. **Sequence Lock Duration**: The semaphore is held only during sequence increment (~1-5ms)
2. **Database Round Trips**: 2 per generation (get/increment sequence + audit log)
3. **Batch Optimization**: Single lock acquisition for batch operations
4. **Hash Computation**: SHA-256 truncated to 16 chars (~0.01ms)

For high-throughput scenarios, consider:
- Using UUID format (no database sequence needed)
- Increasing `SequencePadding` to reduce monthly resets
- Disabling `EnableAuditLogging` if not required
