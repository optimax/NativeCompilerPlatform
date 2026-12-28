program MethodPointerVariableAddress;

{ @@ of a method pointer, the variable's own address as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: @@ of a Method
  Pointer Parameter"): a value parameter's its copy's, a const or var parameter's the caller's variable's, two variables
  holding one method two addresses, none of them the method's code, which @ gives. }

{$APPTYPE CONSOLE}

type
  TNotify = procedure(N: Integer) of object;

  TBox = class
    procedure Show(N: Integer);
  end;

procedure TBox.Show(N: Integer);
begin
  WriteLn('show ', N);
end;

var
  G, H: TNotify;
  Expected: Pointer;

procedure ByValue(E: TNotify);
begin
  WriteLn('value same ', Pointer(@@E) = Expected);
  E(1);
end;

procedure ByConst(const E: TNotify);
begin
  WriteLn('const same ', Pointer(@@E) = Expected);
  E(2);
end;

procedure ByVar(var E: TNotify);
begin
  WriteLn('var same ', Pointer(@@E) = Expected);
  E(3);
end;

procedure ValueWritten(E: TNotify);
begin
  E := nil;
  WriteLn('value written, caller still assigned ', Assigned(G));
end;

procedure ValueSeesChange(E: TNotify);
var
  Saved: TNotify;
begin
  Saved := G;
  G := nil;
  WriteLn('value sees change ', not Assigned(E));
  G := Saved;
end;

procedure ConstChanged(const E: TNotify);
begin
  G := nil;
  WriteLn('const sees change ', not Assigned(E));
end;

var
  B: TBox;
begin
  B := TBox.Create;
  G := B.Show;
  Expected := @@G;
  ByValue(G);
  ByConst(G);
  ByVar(G);
  ValueWritten(G);
  H := B.Show;
  WriteLn('two variables same ', Pointer(@@G) = Pointer(@@H));
  WriteLn('points at code ', Pointer(@@G) = Pointer(@G));
  WriteLn('code ', Pointer(@G) = TMethod(G).Code);
  ValueSeesChange(G);
  ConstChanged(G);
  B.Free;
end.

(* Output:
value same FALSE
show 1
const same TRUE
show 2
var same TRUE
show 3
value written, caller still assigned TRUE
two variables same FALSE
points at code FALSE
code TRUE
value sees change FALSE
const sees change TRUE
*)
