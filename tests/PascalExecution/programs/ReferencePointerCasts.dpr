program ReferencePointerCasts;
{ A pointer cast to a reference to type and back, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Pointer Cast to a
  Reference-to Type"): TRef0(Code) of a Pointer, a typed pointer and a field is the reference whose bits it holds, called
  with and without parentheses, given to a variable, a const parameter and a function's result, counted where a variable
  takes it, so that it keeps the anonymous method when the others let go of it; R2 := TRef0(PPointer(@R)^) a round trip;
  Pointer(PR^) and NativeInt(PR^) of a pointer's target of a reference to type are its bits, not its call; TRef0(Ptr) :=
  R writes the reference where the Pointer is, counted, a var argument too; TRef0(Code) of nil is nil. }
type
  TRef0 = reference to procedure;
  TRefF = reference to function(X: Integer): Integer;
  PRef0 = ^TRef0;
  PRefF = ^TRefF;
  THolder = record
    Code: Pointer;
    R: TRef0;
  end;
  TRefs = array[0..1] of TRef0;

var
  Counter: Integer;

function MakeRef(const Name: string): TRef0;
begin
  Result := procedure begin Inc(Counter); WriteLn('ref ', Name, ' ', Counter) end;
end;

function MakeF(K: Integer): TRefF;
begin
  Result := function(X: Integer): Integer begin Result := X * K end;
end;

procedure CallCode(Code: Pointer);
begin
  TRef0(Code)();
end;

function CodeOf(const R: TRef0): Pointer;
begin
  Result := PPointer(@R)^;
end;

procedure Run(const R: TRef0);
begin
  R();
end;

procedure RunVar(var R: TRef0);
begin
  R();
end;

function Back(Code: Pointer): TRef0;
begin
  Result := TRef0(Code);
end;

var
  R, R2, R3: TRef0;
  F, F2: TRefF;
  Code, P2, Ptr: Pointer;
  H: THolder;
  PR: PRef0;
  PF: PRefF;
  PI: PInteger;
  N: NativeInt;
  Refs: TRefs;

begin
  R := MakeRef('a');
  R2 := TRef0(PPointer(@R)^);
  R2();
  WriteLn(Assigned(R2));
  Code := PPointer(@R)^;
  R3 := TRef0(Code);
  R3();
  TRef0(Code)();
  CallCode(Code);
  WriteLn(PPointer(@R)^ = Code, ' ', PPointer(@R3)^ = Code);
  F := MakeF(3);
  Code := PPointer(@F)^;
  F2 := TRefF(Code);
  WriteLn(F2(5), ' ', TRefF(Code)(7));
  H.Code := PPointer(@R)^;
  H.R := TRef0(H.Code);
  H.R();
  TRef0(H.Code)();
  R := nil;
  R2 := nil;
  R3();
  R3 := nil;
  H.R();
  Code := CodeOf(H.R);
  TRef0(Code)();
  P2 := CodeOf(H.R);
  WriteLn(P2 = Code);
  PR := @H.R;
  R := TRef0(PPointer(PR)^);
  R();
  N := NativeInt(Code);
  R2 := TRef0(Pointer(N));
  R2();

  PR := @R;
  Code := Pointer(PR^);
  WriteLn(Code = PPointer(@R)^);
  N := NativeInt(PR^);
  WriteLn(N = NativeInt(Code));
  F := function(X: Integer): Integer begin Result := X + 100 end;
  PF := @F;
  Code := Pointer(PF^);
  WriteLn(TRefF(Code)(1));
  Code := Pointer(PR^);
  Run(TRef0(Code));
  PI := Code;
  TRef0(PI)();
  Back(Code)();
  R2 := Back(Code);
  R2();
  Ptr := nil;
  TRef0(Ptr) := R;
  TRef0(Ptr)();
  WriteLn(Ptr = Code);
  RunVar(TRef0(Ptr));
  TRef0(Ptr) := nil;
  WriteLn(Ptr = nil);
  Refs[0] := MakeRef('b');
  Refs[1] := TRef0(Pointer(PRef0(@Refs[0])^));
  Refs[1]();
  R := nil;
  R2 := nil;
  Refs[0] := nil;
  Refs[1]();

  Code := nil;
  R := TRef0(Code);
  WriteLn(Assigned(R));
  R := TRef0(nil);
  WriteLn(Assigned(R));
end.

(* Output:
ref a 1
TRUE
ref a 2
ref a 3
ref a 4
TRUE TRUE
15 21
ref a 5
ref a 6
ref a 7
ref a 8
ref a 9
TRUE
ref a 10
ref a 11
TRUE
TRUE
101
ref a 12
ref a 13
ref a 14
ref a 15
ref a 16
TRUE
ref a 17
TRUE
ref b 18
ref b 19
FALSE
FALSE
*)
