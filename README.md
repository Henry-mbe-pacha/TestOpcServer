# TestServersOpc - OPC UA Test Servers

Test OPC UA servers for testing the **OpcUaBridge** application.

## Overview

This repository contains two simulated OPC UA servers used to test the OPC UA Bridge:

- **TestServerLoader** (Port 4840): Simulates a Loader module that produces data
- **TestServerUnloader** (Port 4841): Simulates an Unloader module that receives data

The **OpcUaBridge** application connects to both servers and transfers data from Loader to Unloader.

## Architecture

```
┌─────────────────────┐                    ┌─────────────────────┐
│  TestServerLoader   │                    │ TestServerUnloader  │
│   (Port 4840)       │                    │   (Port 4841)       │
│                     │                    │                     │
│  ProductID ────────►│──── OpcUaBridge ───│────► IncomingProductID
│  Status             │        BRIDGE      │      IncomingStatus
│  Counter            │                    │      ReceivedCount
│  Temperature        │                    │      ReadyToUnload
└─────────────────────┘                    └─────────────────────┘
      SOURCE                                      TARGET
```

## Technology Stack

- **Language**: C# (.NET 10.0)
- **OPC UA Library**: Opc.UaFx by Traeger (v2.20.2.0)
- **License**: Evaluation mode (no server license required for testing)

## Repository Structure

```
TestServersOpc/
├── lib/                     ← Shared OPC UA libraries
│   ├── Opc.UaFx.Advanced.dll
│   ├── BouncyCastle.Crypto.dll
│   └── ... (other dependencies)
│
├── TestServerLoader/        ← Loader simulator (source)
│   ├── Program.cs
│   └── TestServerLoader.csproj
│
└── TestServerUnloader/      ← Unloader simulator (target)
    ├── Program.cs
    └── TestServerUnloader.csproj
```

## TestServerLoader

**Port**: 4840
**Endpoint**: `opc.tcp://localhost:4840/TestServerLoader`

### OPC UA Nodes

| NodeId | Type | Description |
|--------|------|-------------|
| `ns=2;s=ProductID` | String | Product ID (auto-increments: PROD-0001, PROD-0002, ...) |
| `ns=2;s=Status` | Int32 | Status (0=Idle, 1=Loading, 2=Ready) - cycles every 3s |
| `ns=2;s=Counter` | Int32 | Total products loaded |
| `ns=2;s=Temperature` | Double | Simulated temperature (22°C ± 2°C) |

### Behavior

- Cycles through statuses: Idle → Loading → Ready → Idle (every 3 seconds)
- Increments ProductID and Counter when status becomes "Ready"
- Simulates temperature fluctuations

## TestServerUnloader

**Port**: 4841
**Endpoint**: `opc.tcp://localhost:4841/TestServerUnloader`

### OPC UA Nodes

| NodeId | Type | Description |
|--------|------|-------------|
| `ns=2;s=IncomingProductID` | String | Received Product ID (written by OpcUaBridge) |
| `ns=2;s=IncomingStatus` | Int32 | Received Status (written by OpcUaBridge) |
| `ns=2;s=ReceivedCount` | Int32 | Total products received |
| `ns=2;s=ReadyToUnload` | Boolean | Ready to unload (true when IncomingStatus = 2) |

### Behavior

- Listens for data written by OpcUaBridge
- Displays received data in real-time with color-coded console output
- Tracks total products received

## Usage

### 1. Start TestServerLoader

```bash
cd TestServerLoader
dotnet run
```

You should see:
```
=== TestServerLoader - OPC UA Simulation ===
✓ License configured
✓ Nodes created
✓ Server started successfully!

Server URL: opc.tcp://localhost:4840/TestServerLoader
Available nodes:
  - ns=2;s=ProductID
  - ns=2;s=Status
  - ns=2;s=Counter
  - ns=2;s=Temperature

[14:30:00] Status: Idle     | ProductID: PROD-0001 | Counter:   1 | Temp: 21.5°C
[14:30:03] Status: Loading  | ProductID: PROD-0001 | Counter:   1 | Temp: 22.8°C
...
```

### 2. Start TestServerUnloader

```bash
cd TestServerUnloader
dotnet run
```

You should see:
```
=== TestServerUnloader - OPC UA Simulation ===
✓ License configured
✓ Nodes created
✓ Server started successfully!

Server URL: opc.tcp://localhost:4841/TestServerUnloader
Available nodes:
  - ns=2;s=IncomingProductID
  - ns=2;s=IncomingStatus
  - ns=2;s=ReceivedCount
  - ns=2;s=ReadyToUnload

Waiting for data from OpcUaBridge...
```

### 3. Configure OpcUaBridge

In OpcUaBridge, create:

**Endpoints**:
- Loader: `opc.tcp://localhost:4840/TestServerLoader`
- Unloader: `opc.tcp://localhost:4841/TestServerUnloader`

**Routes**:
- `Loader.ProductID` → `Unloader.IncomingProductID`
- `Loader.Status` → `Unloader.IncomingStatus`

### 4. Start OpcUaBridge

Once OpcUaBridge is running, you'll see data flowing:

**TestServerLoader** continues simulating:
```
[14:35:06] Status: Ready    | ProductID: PROD-0002 | Counter:   2 | Temp: 23.2°C
```

**TestServerUnloader** receives data:
```
[14:35:06] ✓ NEW PRODUCT RECEIVED: PROD-0002 (Total: 2)
[14:35:06] ↻ Status changed: Ready (2)
```

## License

**OPC UA Library**: Opc.UaFx.Advanced by Traeger (Evaluation Mode)
- Client license: Configured from OpcUaBridge license
- Server license: Running in evaluation mode (unlimited for testing)

## Author

Harold Henry Mbendefo
Project: PaVis - OPC UA Bridge
