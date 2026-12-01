# Bejo Learn frontend

React + TypeScript + Vite frontend med Tailwind CSS og Microsoft Entra External ID.

## Lokal udvikling

```bash
npm install
copy .env.example .env.local
npm run dev
```

Udfyld `VITE_ENTRA_CLIENT_ID` i `.env.local` med **Application (client) ID** fra
app-registreringen i `bejolearn.onmicrosoft.com`. Registrer samtidig
`http://localhost:5173` som en **Single-page application** redirect URI.

`VITE_ENTRA_AUTHORITY` skal være tenantens canonical authority URL i formatet
`https://<tenant-id>.ciamlogin.com/<tenant-id>`. User flowet vælges ved at
tilknytte applikationen under **Use → Applications** i Entra, og user
flow-navnet skal derfor ikke føjes til authority-URL'en.

## Loginudbydere

Email/password og sociale loginudbydere konfigureres i Entra External ID-user
flowet, ikke med client secrets i React-appen. Tilføj Google, Facebook eller
LinkedIn som identity providers i tenantens brugerflow. Når de er aktiveret
der, vises de på Microsofts hosted login-side, som åbnes af knappen i appen.

Frontend’en må kun indeholde en public client ID. Client secrets, Graph secrets
og andre hemmeligheder skal ligge på backend eller i Azure.
