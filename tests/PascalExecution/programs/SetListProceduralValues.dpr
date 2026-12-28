program SetListProceduralValues;

{ A function's procedural value in the bracketed list given to a set parameter, called for its result, as dcc64 37.0 calls
  it (TO-DO-PAS "Native Pascal: A Function's Procedural Value in a Set Parameter's List", its probes): a variable of a
  function type and one of a method's, first, last and alone in the list, to a const and a value parameter, each call made
  once in the list's order; in an assignment's list and in's too. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TS = set of Byte;
  TF = function: Integer;
  TObj = class
    function M: Integer;
  end;
  TM = function: Integer of object;

var
  FV: TF;
  MV: TM;
  O: TObj;
  S: TS;
  Calls: Integer;

function TObj.M: Integer;
begin
  Inc(Calls);
  Result := 7;
end;

function F: Integer;
begin
  Inc(Calls);
  Result := Calls + 2;
end;

procedure Show(const X: TS);
var
  E: Byte;
begin
  for E in X do Write(' ', E);
  Writeln;
end;

procedure TakeSet(const X: TS);
begin
  Show(X);
end;

procedure TakeVal(X: TS);
begin
  Show(X);
end;

procedure TakeTwo(const X: TS; const Y: TS);
begin
  Show(X + Y);
end;

begin
  FV := F;
  O := TObj.Create;
  MV := O.M;
  TakeSet([FV]);
  TakeSet([FV, 1]);
  TakeSet([1, FV]);
  TakeVal([FV]);
  TakeSet([FV, FV]);
  TakeTwo([FV], [FV]);
  S := [FV];
  Show(S);
  TakeSet([F]);
  TakeSet([MV]);
  TakeSet([MV, FV]);
  if 5 in [FV] then Writeln('in') else Writeln('out');
  Writeln(Calls);
  O.Free;
end.

(* Output:
 3
 1 4
 1 5
 6
 7 8
 9 10
 11
 12
 7
 7 15
out
14
*)
