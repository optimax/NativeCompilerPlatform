program CopyResultTypes;

{ Copy's result type of each kind of argument, named in E2010 as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: Copy's
  Result Type of Other Arguments", its probes): a ShortString's 'ShortString', a string[10] type's its name, a string's
  'string', an AnsiString's 'AnsiString', a Char's, a PChar's, a Variant's and an OleVariant's 'string', an AnsiChar's
  and a PAnsiChar's 'AnsiString'. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TS10 = string[10];

var
  SS: ShortString;
  S10: TS10;
  S: string;
  AS1: AnsiString;
  C: Char;
  AC: AnsiChar;
  PC: PChar;
  PA: PAnsiChar;
  V: Variant;
  OV: OleVariant;
  I: Integer;

begin
  I := Copy(SS, 1, 3);
  I := Copy(S10, 1, 2);
  I := Copy(S, 1, 3);
  I := Copy(AS1, 1, 3);
  I := Copy(C, 1, 1);
  I := Copy(AC, 1, 1);
  I := Copy(PC, 1, 3);
  I := Copy(PA, 1, 3);
  I := Copy(V, 1, 3);
  I := Copy(OV, 1, 3);
end.
