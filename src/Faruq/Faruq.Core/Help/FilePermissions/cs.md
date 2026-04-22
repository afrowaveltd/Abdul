# Oprávnění souborů
<!--type:page-->
<!--tags:permissions,security,samba-->
<!--related:PathSecurity,Configuration-->
----

Abdul používá Samba AD DC pro autentifikaci a vynucování oprávnění na souborových serverech.

## Jak funguje autentifikace

1. Uživatelský klient se připojí k Babel Hub s přihlašovacími údaji
2. Babel Hub autentifikuje vůči Samba AD DC
3. Atlas přijme kontext autentifikovaného uživatele
4. Při přístupu k souborům Atlas může zosobnit uživatele přes LDAP group proxy (režim `LdapGroupProxy`)
5. PathGuard zajistí, že cesta je v povolených adresářích

## Režimy zosobnění

| Režim           | Popis                                                       |
|-----------------|--------------------------------------------------------------|
| LdapGroupProxy  | Atlas proxyuje operace se soubory pomocí AD skupin uživatele |
| None            | Žádné zosobnění; Atlas běží s oprávněními vlastního procesu |

## Mapování AD skupin

Když je `LdapGroupProxy` aktivní:
- AD skupiny uživatele jsou resolvovány při připojení
- Členství ve skupinách určuje přístupová oprávnění k souborům
- `DefaultPolicy` se aplikuje, když přístup na základě skupin nelze určit

## Nastavení Samba AD DC

1. Nainstalujte Samba AD DC na váš doménový řadič
2. Nakonfigurujte DNS a Kerberos pro doménu
3. Připojte server Atlas k doméně
4. Nastavte `Impersonation.Mode` na `LdapGroupProxy` v konfiguraci Atlas
5. Ujistěte se, že Atlas má odpovídající service principal names