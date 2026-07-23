# 🧪 Swagger API Testing Guide & Sample Data Handbook
## Real-Time Ride Matching System (.NET 9 Web API)

---

## 1. Quick Start Guide

### Step 1: Launch the API Server
Open PowerShell / Terminal in the project root (`d:\Projects\POC\Assignment`):
```bash
dotnet run --project src/Presentation/RideMatching.Api/RideMatching.Api.csproj
```
The server will bind and start listening at **`http://localhost:5000`**.

### Step 2: Open Interactive Swagger UI
Open your browser and navigate to:
👉 **`http://localhost:5000/swagger`**

### Step 3: Health Check Probe
Verify that the server is active:
👉 **`http://localhost:5000/health`** (Expected response: `{"status":"Healthy"}`)

---

## 2. Authentication Setup in Swagger UI

The API enforces role-based authorization and resource ownership checks (BOLA protection):
- **Driver Requests**: Enforce `DriverOnly` policy.
- **Rider Requests**: Enforce `RiderOnly` policy.

### How to Authenticate in Swagger UI:
1. Click the green **Authorize 🔓** button at the top right of the Swagger UI page.
2. In the `Value` box, type:
   - For Driver requests: `Bearer driver-{driver-id-guid}`
   - For Rider requests: `Bearer rider-{rider-id-guid}`
3. Click **Authorize**, then click **Close**.

---

## 3. Complete Step-by-Step Testing Flow (Sequential Walkthrough)

To simulate a real-world ride lifecycle, execute endpoints in the exact order below:

```mermaid
graph TD
    A[1. Register Driver] --> B[2. Update Driver Location]
    B --> C[3. Set Driver Online]
    C --> D[4. Register Rider]
    D --> E[5. Request Ride]
    E --> F[6. Query Ride Status]
    F --> G[7. Complete Ride]
```

---

### Step 1: Register a New Driver
- **Endpoint**: `POST /api/v1/drivers`
- **Auth Required**: None (Public Registration)
- **Description**: Registers a new driver entity in the system.

#### Copy-Paste Sample Request Body:
```json
{
  "name": "Sarah Connor",
  "phone": "+15551234567",
  "vehicleDetails": "Tesla Model Y 2025 (Black)"
}
```

#### Expected Response (`201 Created`):
```json
{
  "id": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "name": "Sarah Connor",
  "phone": "+15551234567",
  "vehicleDetails": "Tesla Model Y 2025 (Black)",
  "currentLocation": null,
  "status": "Offline",
  "rating": 5.0
}
```
👉 **Copy the returned `id` GUID for the next steps!** *(Example: `e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7`)*

---

### Step 2: Update Driver Telemetry / Location
- **Endpoint**: `PATCH /api/v1/drivers/{id}/location`
- **Auth Required**: `Bearer driver-{driver-id}` *(Click Authorize in Swagger and set `Bearer driver-e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7`)*
- **Path Parameter**: `{id}` = `e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7`

#### Copy-Paste Sample Request Body (San Francisco Downtown):
```json
{
  "latitude": 37.7749,
  "longitude": -122.4194
}
```

#### Expected Response (`200 OK`):
```json
{
  "id": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "name": "Sarah Connor",
  "phone": "+15551234567",
  "vehicleDetails": "Tesla Model Y 2025 (Black)",
  "currentLocation": {
    "latitude": 37.7749,
    "longitude": -122.4194
  },
  "status": "Offline",
  "rating": 5.0
}
```

---

### Step 3: Driver Goes Online
- **Endpoint**: `PATCH /api/v1/drivers/{id}/status`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Path Parameter**: `{id}` = `e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7`

#### Copy-Paste Sample Request Body:
```json
1
```
*(Note: `0 = Offline`, `1 = Online`, `2 = OnTrip`)*

#### Expected Response (`200 OK`):
```json
{
  "id": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "status": "Online"
}
```

---

### Step 4: Register a New Rider
- **Endpoint**: `POST /api/v1/riders`
- **Auth Required**: None (Public Registration)

#### Copy-Paste Sample Request Body:
```json
{
  "name": "Kyle Reese",
  "phone": "+15559876543",
  "email": "kyle.reese@example.com"
}
```

#### Expected Response (`201 Created`):
```json
{
  "id": "a007b5a8-5e88-46aa-acaf-d102e3b2e591",
  "name": "Kyle Reese",
  "phone": "+15559876543",
  "email": "kyle.reese@example.com",
  "rating": 5.0
}
```
👉 **Copy the returned rider `id` GUID!** *(Example: `a007b5a8-5e88-46aa-acaf-d102e3b2e591`)*

---

### Step 5: Request a Ride (Real-Time Matching Triggered)
- **Endpoint**: `POST /api/v1/rides`
- **Auth Required**: `Bearer rider-{rider-id}` *(Set `Bearer rider-a007b5a8-5e88-46aa-acaf-d102e3b2e591` in Authorize)*
- **Header Parameter**: `X-Idempotency-Key` = `test-key-uuid-001` (Prevents duplicate requests)

#### Copy-Paste Sample Request Body (100m pickup distance from driver):
```json
{
  "riderId": "a007b5a8-5e88-46aa-acaf-d102e3b2e591",
  "pickupLatitude": 37.7750,
  "pickupLongitude": -122.4195,
  "dropoffLatitude": 37.7850,
  "dropoffLongitude": -122.4095
}
```

#### Expected Response (`201 Created`):
```json
{
  "id": "c1cbc603-bdc2-40df-8924-f725a3962637",
  "riderId": "a007b5a8-5e88-46aa-acaf-d102e3b2e591",
  "driverId": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "pickupLocation": {
    "latitude": 37.7750,
    "longitude": -122.4195
  },
  "dropoffLocation": {
    "latitude": 37.7850,
    "longitude": -122.4095
  },
  "status": "DriverAssigned",
  "estimatedFare": 24.16,
  "fare": null,
  "distanceKm": 11.48,
  "requestedAtUtc": "2026-07-23T22:50:00Z"
}
```
👉 **Notice**: The real-time matching engine instantly found online driver `Sarah Connor` within 100m, locked the driver atomically, and set status to **`DriverAssigned`**!

---

### Step 6: Query Ride Status
- **Endpoint**: `GET /api/v1/rides/{id}`
- **Auth Required**: `Bearer rider-{rider-id}` or `Bearer driver-{driver-id}`
- **Path Parameter**: `{id}` = `c1cbc603-bdc2-40df-8924-f725a3962637`

#### Expected Response (`200 OK`):
```json
{
  "id": "c1cbc603-bdc2-40df-8924-f725a3962637",
  "riderId": "a007b5a8-5e88-46aa-acaf-d102e3b2e591",
  "driverId": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "status": "DriverAssigned",
  "estimatedFare": 24.16
}
```

---

### Step 7: Driver Completes the Ride
- **Endpoint**: `PATCH /api/v1/rides/{id}/complete`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Path Parameter**: `{id}` = `c1cbc603-bdc2-40df-8924-f725a3962637`

#### Copy-Paste Sample Request Body:
```json
{
  "driverId": "e4a7e371-2ed1-4d15-a6e5-42aee50dc2a7",
  "finalFare": 24.50
}
```

#### Expected Response (`200 OK`):
```json
{
  "id": "c1cbc603-bdc2-40df-8924-f725a3962637",
  "status": "Completed",
  "fare": 24.50,
  "completedAtUtc": "2026-07-23T22:52:00Z"
}
```

---

## 4. Advanced Security & Edge-Case Verification Endpoints

| Scenario | Action / Header | Expected Status | Result Details |
| :--- | :--- | :--- | :--- |
| **BOLA Unauthorized Access** | Request driver location update using another driver's token or no token. | `401 Unauthorized` | Access blocked by `ApiKeyAuthenticationHandler`. |
| **Idempotency Duplicate** | Resend `POST /api/v1/rides` with same `X-Idempotency-Key` header. | `200 OK` (Cached) | Returns cached JSON body instantly without re-processing. |
| **Invalid Coordinates** | Request ride with `pickupLatitude = 95.0` (out of range). | `400 Bad Request` | `FluentValidation` rejects invalid latitude. |
| **Invalid Phone Number** | Register driver with `phone = "123"` (invalid format). | `400 Bad Request` | E.164 Regex validator rejects phone format. |
