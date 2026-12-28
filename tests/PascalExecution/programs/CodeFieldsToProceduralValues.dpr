program CodeFieldsToProceduralValues;
{ A record's field of a procedural type declared stdcall, Delphi's code pointer, given to a var or an out parameter of a
  procedural value's call, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Code Field Given to a Procedural
  Value's var Parameter"): through a plain procedural variable, a procedural parameter, a method pointer, a reference to
  a procedure, a function's result kept, a record's field of a type without a convention and an object's procedural
  field, of a field of a record variable, of a pointer's record and of an object's record, the field read back as the
  callee wrote it (@R.Hook = @Thrice) and called; in a routine, a method and the main block. Its expected output is
  dcc64's, the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

type
  THook = function(X: Integer): Integer; stdcall;
  TRec = record
    Hook: THook;
    Other: THook;
  end;
  PRec = ^TRec;
  TSetter = procedure(var H: THook);
  TGetter = procedure(out H: THook);
  TCounter = function(var H: THook; N: Integer): Integer;
  TMethodSetter = procedure(var H: THook) of object;
  TRefSetter = reference to procedure(var H: THook);
  TSetters = record
    Setter: TSetter;
  end;

  THolder = class
    R: TRec;
    Setter: TSetter;
    procedure Assign(var H: THook);
    procedure Run(S: TSetter);
  end;

function Twice(X: Integer): Integer; stdcall;
begin
  Result := X * 2;
end;

function Thrice(X: Integer): Integer; stdcall;
begin
  Result := X * 3;
end;

procedure SetHook(var H: THook);
begin
  H := Thrice;
end;

procedure GetHook(out H: THook);
begin
  H := Twice;
end;

procedure SwapHook(var H: THook);
begin
  if @H = @Twice then
    H := Thrice
  else
    H := Twice;
end;

function CountHook(var H: THook; N: Integer): Integer;
begin
  Result := H(N);
  H := Thrice;
end;

procedure NilHook(var H: THook);
begin
  H := nil;
end;

procedure THolder.Assign(var H: THook);
begin
  H := Twice;
end;

procedure THolder.Run(S: TSetter);
begin
  R.Hook := Twice;
  S(R.Hook);
  WriteLn('method: ', @R.Hook = @Thrice, ' ', R.Hook(4));
  Setter(R.Other);
  WriteLn('method field: ', R.Other(5));
end;

function Pick: TSetter;
begin
  Result := SwapHook;
end;

procedure Show(const What: string; const R: TRec);
begin
  Write(What, ': ');
  if Assigned(R.Hook) then Write(R.Hook(10)) else Write('nil');
  Write(' ');
  if Assigned(R.Other) then Write(R.Other(10)) else Write('nil');
  WriteLn;
end;

procedure InRoutine(S: TSetter; G: TGetter);
var
  R: TRec;
  P: PRec;
  C: TCounter;
  M: TMethodSetter;
  F: TRefSetter;
  Ss: TSetters;
  H: THolder;
begin
  R.Hook := Twice;
  R.Other := nil;
  S(R.Hook);
  G(R.Other);
  Show('parameters', R);
  New(P);
  P^.Hook := Twice;
  P^.Other := Twice;
  S(P^.Hook);
  S(P.Other);
  Show('pointer', P^);
  Dispose(P);
  C := CountHook;
  R.Hook := Twice;
  WriteLn('counter: ', C(R.Hook, 7), ' ', R.Hook(7));
  H := THolder.Create;
  M := H.Assign;
  R.Hook := Thrice;
  M(R.Hook);
  WriteLn('method pointer: ', R.Hook(1));
  F := procedure(var X: THook)
    begin
      X := Thrice;
    end;
  R.Hook := Twice;
  F(R.Hook);
  WriteLn('reference: ', R.Hook(2));
  Ss.Setter := NilHook;
  Ss.Setter(R.Hook);
  Show('field', R);
  R.Hook := Twice;
  Pick()(R.Hook);
  WriteLn('result: ', R.Hook(3));
  H.Setter := SetHook;
  H.Run(SwapHook);
  H.Free;
end;

var
  R: TRec;
  S: TSetter;
  H: THolder;
begin
  InRoutine(SetHook, GetHook);
  S := SwapHook;
  R.Hook := Twice;
  R.Other := Thrice;
  S(R.Hook);
  S(R.Other);
  Show('main', R);
  H := THolder.Create;
  H.R.Hook := Twice;
  S(H.R.Hook);
  WriteLn('object: ', H.R.Hook(6));
  H.Free;
end.

(* Output:
parameters: 30 20
pointer: 30 30
counter: 14 21
method pointer: 2
reference: 6
field: nil 20
result: 9
method: TRUE 12
method field: 15
main: 30 20
object: 18
*)
