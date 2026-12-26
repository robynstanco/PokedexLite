# Azure infrastructure

The `Provision Azure infrastructure` workflow deploys the React UI to Azure Static Web Apps and the .NET API to a Linux Azure App Service. It uses `azure/bicep-deploy@v2` with the ARM templates in this directory.

## Configure Azure authentication

Configure an Azure app registration or user-assigned managed identity for GitHub Actions with a federated credential for this repository and the branch used to run the workflow (the default branch is `master`). Grant it Contributor access to the subscription, because the first deployment creates a resource group and the second deploys into it. Add these repository secrets:

- `AZURE_CLIENT_ID`
- `AZURE_TENANT_ID`
- `AZURE_SUBSCRIPTION_ID`

The workflow uses OpenID Connect; it does not need a client secret.

## Build, test, and publish

A push to `master` runs `Provision Azure infrastructure`. After provisioning succeeds, it calls `Build, test, and publish` for the same commit and resources. The called workflow lints, tests, and builds the UI, tests the API, and deploys only if the checks pass. Pull requests do not run these workflows. The UI lockfile is committed; use `npm ci` to install its exact dependencies. Configure these repository variables for automatic runs:

- `AZURE_RESOURCE_GROUP`
- `AZURE_LOCATION`
- `AZURE_STATIC_WEB_APP_NAME`
- `AZURE_API_APP_NAME`
- `AZURE_APP_SERVICE_PLAN_NAME`

Manual runs start from `Provision Azure infrastructure` and require all five values as inputs; the same resource names are passed to publishing. The Azure identity used by both workflows needs subscription Contributor access to create the resource group and deploy infrastructure, and permissions to deploy to both apps.

Provisioning and publishing share a repository-wide Azure operations queue, so they cannot modify resources concurrently, even when started from different branches. This also serializes operations targeting different resources. GitHub queues up to 100 pending jobs and orders them by when they enter the queue, not by commit or dispatch time.

The API's ASP.NET Core CORS policy reads allowed origins from `Cors:AllowedOrigins`. Provisioning sets `Cors__AllowedOrigins__0` to the Static Web App's default HTTPS origin and clears the App Service CORS allowlist so it does not override the API policy. Update the application settings or template for additional origins; reprovisioning reapplies the template's settings.

## Provision

Run **Actions → Provision Azure infrastructure → Run workflow** and provide a resource group, location, globally unique Static Web App name, globally unique API App Service name, and App Service plan name. This also starts the build and deployment after provisioning succeeds. For an existing resource group, provide its existing location: Azure does not allow changing that location. The React app uses the Free Static Web Apps tier. The API uses the Free F1 Linux App Service plan; availability and limits vary by region and subscription.

The workflow prints the deployed resource URLs from the ARM deployment outputs. Provisioning reapplies the ARM templates on every push, including the API application settings and CORS configuration described above.
