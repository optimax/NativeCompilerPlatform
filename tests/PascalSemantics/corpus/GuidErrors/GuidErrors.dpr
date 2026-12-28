program GuidErrors;
{ TGUID constants from strings (TO-DO-PAS "Native Pascal: GUID Constants from Strings"): a malformed GUID (E2204), in a
  typed constant, an argument and an assignment, and a string variable where a TGUID is expected, which only a constant
  converts to (E2010). Written for these checks. }

const
  Short: TGUID = '{00021401-0000-0000-C000}';
  NoBraces: TGUID = '00021401-0000-0000-C000-000000000046';
  NotHex: TGUID = '{0002140G-0000-0000-C000-000000000046}';

procedure Take(const ID: TGUID);
begin
end;

var
  S: string;
  G: TGUID;

begin
  G := S;
  G := '{bad}';
  Take('{00021401-0000-0000-C000-00000000004}');
  Take(S);
end.
