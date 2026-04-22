# File Permissions
<!--type:page-->
<!--tags:permissions,security,samba-->
<!--related:PathSecurity,Configuration-->
----

Abdul uses Samba AD DC for authentication and permission enforcement on file servers.

## How Authentication Works

1. A UserClient connects to Babel Hub with credentials
2. Babel Hub authenticates against Samba AD DC
3. Atlas receives the authenticated user context
4. When accessing files, Atlas may impersonate the user via LDAP group proxy (`LdapGroupProxy` mode)
5. PathGuard ensures the path is within allowed directories

## Impersonation Modes

| Mode            | Description                                                  |
|-----------------|--------------------------------------------------------------|
| LdapGroupProxy  | Atlas proxies file operations using the user's AD group memberships |
| None            | No impersonation; Atlas runs with its own process permissions |

## AD Group Mapping

When `LdapGroupProxy` is active:
- User's AD groups are resolved at connection time
- Group memberships determine file access permissions
- The `DefaultPolicy` applies when group-based access cannot be determined

## Samba AD DC Setup

1. Install Samba AD DC on your domain controller
2. Configure DNS and Kerberos for the domain
3. Join the Atlas server to the domain
4. Set `Impersonation.Mode` to `LdapGroupProxy` in Atlas configuration
5. Ensure Atlas has appropriate service principal names