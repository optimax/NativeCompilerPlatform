program FlowDeclaredNeverUsed;

{ H2164 of each kind of variable declared and never used: locals, value and var
  parameters, globals, inline variables at the end of their block.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TRec = record A, B: Integer; end;
  TFoo = class
    F: Integer;
    procedure M;
    class procedure CM;
  end;

var
  GUnused: Integer;
  GUsed: Integer;
  GOnlyWritten: Integer;

procedure Unused1;
var
  A: Integer;
  S: string;
  R: TRec;
  O: TObject;
  D: Double;
  Arr: array[0..3] of Integer;
  P: PInteger;
begin
end;

procedure Unused2(X: Integer; var Y: Integer; const Z: Integer; out W: Integer);
var
  I, J, K: Integer;
begin
  I := 1;
  WriteLn(I);
end;

function Unused3: Integer;
var
  Q: Integer;
begin
  Result := 1;
end;

procedure Outer;
var
  OuterVar: Integer;
  OuterUsedByNested: Integer;
  procedure Nested;
  var
    NestedVar: Integer;
  begin
    WriteLn(OuterUsedByNested);
  end;
begin
  Nested;
end;

procedure TFoo.M;
var
  MV: Integer;
begin
end;

class procedure TFoo.CM;
var
  CV: string;
begin
end;

procedure InlineVars;
begin
  var IV: Integer;
  var IW := 5;
  for var LV := 1 to 2 do ;
end;

procedure OnlyWritten;
var
  WV: Integer;
  WS: string;
begin
  WV := 5;
  WS := 'a';
end;

begin
  GUsed := 1;
  GOnlyWritten := 2;
  WriteLn(GUsed);
  var MainInline: Integer;
  Unused1; Outer; InlineVars; OnlyWritten;
end.
