# Seeds inventory stock for every catalog product/size (as the shopadmin Keycloak user, through Kong).
# Inventory storage is ephemeral, so re-run this after an inventory-pod restart. The Playwright e2e
# (e2e/) assumes stock > 0 so the checkout decrement is observable.
$ErrorActionPreference = "Stop"
$tok = (curl.exe -s -H "Host: keycloak.localhost" `
  --data-urlencode "grant_type=password" --data-urlencode "client_id=threadly-web" `
  --data-urlencode "username=shopadmin" --data-urlencode "password=password" --data-urlencode "scope=openid" `
  http://localhost/realms/shopa/protocol/openid-connect/token | ConvertFrom-Json).access_token
$auth = @{ Authorization = "Bearer $tok" }
$n = 0
foreach ($p in (Invoke-RestMethod "http://localhost/products")) {
  foreach ($s in $p.sizes) {
    Invoke-RestMethod -Method Post -Uri "http://localhost/inventory/$($p.id)/adjust" -Headers $auth `
      -ContentType "application/json" -Body (@{ size = $s; delta = 100 } | ConvertTo-Json) | Out-Null
    $n++
  }
}
Write-Host "Seeded $n SKUs (+100 each)."
