# escape=`
# DRAFT, not yet built: needs Docker Desktop in Windows-containers mode (see README.md).
FROM mcr.microsoft.com/windows/servercore/iis:20261110-windowsservercore-ltsc2025
SHELL ["powershell", "-NoProfile", "-Command", "$ErrorActionPreference = 'Stop';"]

# Windows Authentication (Negotiate + NTLM). Without a domain, Negotiate falls back to NTLM inside SPNEGO.
RUN Install-WindowsFeature Web-Windows-Auth

# Local test account used by --ntlm / --negotiate / --anyauth (test-only credentials).
RUN net user curltest 'Curl-Review-2026!' /add /passwordchg:no; `
    net localgroup IIS_IUSRS curltest /add

# /auth needs Windows Authentication; / stays anonymous as a control.
RUN New-Item -ItemType Directory C:\inetpub\wwwroot\auth | Out-Null; `
    Set-Content C:\inetpub\wwwroot\hello.txt 'hello from iis (anonymous)'; `
    Set-Content C:\inetpub\wwwroot\auth\hello.txt 'hello from iis (windows auth)'; `
    Import-Module WebAdministration; `
    Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location 'Default Web Site/auth' `
      -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $false; `
    Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location 'Default Web Site/auth' `
      -Filter 'system.webServer/security/authentication/windowsAuthentication' -Name enabled -Value $true

EXPOSE 80
