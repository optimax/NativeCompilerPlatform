program ClassOfQualified;

{ A dotted name after class of in a type section (TO-DO-PAS "Native Pascal: A Qualified Name After class of"): dcc64
  37.0 reads it past a dot only after a unit's name (System.TObject, the program's own name); after a class's or a
  record's name, or one it does not know, E2029 "';' expected but '.' found" at the first dot, which it takes as the
  declaration's semicolon, the name after it the next declaration's, whose '=' it wants at the token after it ("'='
  expected but ';' found" where that is on another line; within 10 columns of the first error on its line, nothing), the
  rest skipped up to the semicolon; the declarations after it and the routines are bound (E2003). The name before the dot
  dcc64 binds at the section's end, a record's E2021 and an unknown name's E2003 left out on the line of the error just
  before them, as here in sections of their own. }

{$APPTYPE CONSOLE}

type
  TFoo = class end;
  TOuter = class
  type
    TInner = class end;
  end;
  TRecOuter = record
  type
    TInner = class end;
  end;
  TUnitQualified = class of System.TObject;
  TProgramQualified = class of ClassOfQualified.TFoo;
  TNested = class of TOuter.TInner;
  TDeeper = class of TOuter.TInner.TFoo;
  THinted = class of TOuter.TInner deprecated;
  TSemicolonBelow = class of TOuter.TInner
  ;
  TDotAbove = class of TOuter.
  TInner;
  TAfter = Integer;

type
  TOfRecord = class of TRecOuter.TInner;

type
  TUnknown = class of Nope.TFoo;

var
  V: TAfter;
  C: TNested;

procedure Bound;
begin
  WriteLn(Missing1);
end;

begin
  V := 1;
  C := nil;
  WriteLn(Missing2);
end.
