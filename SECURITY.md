# RDC API — security model

This API handles **check images and MICR data**. Treat all traffic and storage as **highly sensitive**.

## Transport

- **HTTPS only** in all non-local environments. The host should terminate TLS with a valid server certificate (e.g. Azure App Service, Application Gateway, or reverse proxy).
- **TLS 1.2+** at the edge; disable legacy protocols at the load balancer.
- For **defense in depth**, the native iPad app can implement **certificate/public key pinning** against your API hostname so a compromised CA or MITM on device traffic is harder. Plan this with the mobile team; it is enforced on the client, not in ASP.NET Core.

## Authentication and authorization

- The API uses **JWT Bearer** tokens (**OIDC**), configured for **Microsoft Entra ID** (Azure AD) or any standards-compliant provider that issues access tokens your API validates (`Authentication:Bearer:Authority`, `Authentication:Bearer:Audience`).
- **Default deny**: endpoints require an authenticated user unless marked `[AllowAnonymous]` (e.g. health probes).
- **Next step (recommended)**: add **authorization policies** so `PropertyLocationId` in the body must match **claims** issued by your IdP (e.g. `location_id`, `scp` / role). Do not rely on client-supplied location alone.

## Configuration secrets

- Never commit tenant IDs, client secrets, or signing keys. Use **Azure Key Vault**, **environment variables**, or **.NET User Secrets** for local development.
- Rotate app registration secrets and certificates per your org’s policy.

## Rate limiting

- `POST` check capture uses a **fixed window** rate limit per **IP + subject** (`check-capture` policy). Tune limits when you have real traffic profiles.
- Behind a reverse proxy, **forwarded headers** are enabled so the client IP reflects `X-Forwarded-For` when configured correctly on the proxy.

## Logging and monitoring

- Do **not** log raw check images, full MICR lines, or full account numbers. Prefer opaque **submission IDs** and counts only.
- Use structured logging and central retention aligned with **PCI / banking** and **Public Storage** policies.

## iPad app (mobile) checklist

- Acquire tokens with **MSAL** (or your IdP’s SDK) using the **native** redirect flow appropriate for iOS (**PKCE** for public clients).
- Send `Authorization: Bearer <access_token>` on API calls.
- Store tokens in the **iOS keychain**; avoid persisting refresh tokens longer than policy allows.
- Pin TLS if required by your security review.

## Operational hardening

- **WAF** or API Management in front of the API for geo/IP rules if needed.
- **Private networking** (e.g. private endpoint + VPN / ExpressRoute) where architecture allows.
- **Dependency and container scanning** in CI; keep `SixLabors.ImageSharp` and all packages updated for security patches.
