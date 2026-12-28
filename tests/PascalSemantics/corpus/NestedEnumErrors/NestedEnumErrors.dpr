program NestedEnumErrors;

{ A nested enumeration's names seen beside the names that are not (TO-DO-PAS "Native Pascal: A Nested Enumeration's
  Names Seen in Its Unit"), on dcc64 37.0's lines: the types' own names, a scoped enumeration's names and type, and the
  names of an enumeration nested in a class of the unit's implementation are E2003 (dcc64 reports nothing after
  TMode.mOne's, so it comes last); a program's own class's names and the unit's are seen. }

uses NestedEnumErrorsBase;

type
  TLocal = class
  type
    TLocalKind = (qA, qB);
  end;

var
  X: TKind;
  Y: TShade;
begin
  Writeln(Ord(mTwo));
  Writeln(Ord(qB), Ord(rGreen), Ord(kZ));
  Writeln(Ord(hA));
  Writeln(Ord(TMode.mOne));
end.
