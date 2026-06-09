You are a senior .NET architect.

I have an existing ASP.NET Core Identity service that currently uses symmetric JWT authentication (HMAC with a shared secret). I want to migrate it to a production-grade asymmetric authentication system using RSA keys and OpenID Connect standards.

Please refactor and extend my Identity service to support the following:

1. Replace symmetric JWT (secret-based) with asymmetric signing using RSA (private/public key pair).

   * Use RS256 algorithm.
   * Store and load private key securely (for development you can use local files or embedded key, but structure it for production use).
   * Expose public key.

2. Implement OpenID Connect discovery endpoint:

   * `/.well-known/openid-configuration`
   * Include issuer, jwks_uri, token endpoint, etc.

3. Implement JWKS endpoint:

   * `/.well-known/jwks.json`
   * Return public keys in proper JWKS format (kid, kty, n, e).

4. Update JWT token generation:

   * Include standard claims: sub, iss, aud, exp, iat
   * Include custom claims: userId, role, sellerId, customerId (if exists)
   * Add `kid` to header

5. Configure Gulafshan.API (resource server) to validate tokens using:

   * `Authority` (pointing to Identity service)
   * Automatic discovery via `.well-known/openid-configuration`
   * No shared secret

6. Ensure:

   * Token validation uses public key only
   * No calls to Identity service per request
   * Proper caching of JWKS

7. Provide full working code:

   * Program.cs configuration
   * RSA key generation/loading
   * Token service
   * Discovery endpoint controller
   * JWKS endpoint controller

8. Follow clean architecture principles:

   * Separate infrastructure and application logic
   * Use dependency injection
   * Avoid hardcoding values

9. Add comments explaining:

   * Why asymmetric is more secure
   * How key rotation would work

Important:

* Do NOT use external identity providers.
* Build a custom lightweight identity server.
* Keep it production-ready but understandable.

Output complete working code with explanation.
