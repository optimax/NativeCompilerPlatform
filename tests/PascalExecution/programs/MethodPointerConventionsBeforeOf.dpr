program MethodPointerConventionsBeforeOf;
{ A procedural type with calling conventions between its parameters and of object (TO-DO-PAS "Native Pascal: A Calling
  Convention Before of object in a Procedural Type, as dcc64"): procedure(X: Integer) cdecl of object, stdcall, register,
  pascal, winapi and safecall of object, a function's, one of no parameters, a variable's type of that form; several
  conventions before of object, and one after it too, the type's convention the last of them, as dcc64 37.0 takes it, a
  method of two conventions taking its last too; each a method pointer of a method of that convention, called, its
  TMethod's Data the object. A const record of 12 bytes and one of 3 through such a type pass as its convention passes
  them: by reference under register (the routine sees the caller's record change), by reference only above 8 bytes under
  cdecl. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}

type
  TBig = record
    A, B, C: Integer;
  end;

  TSmall = record
    A, B, C: Byte;
  end;

  TC = procedure(X: Integer) cdecl of object;
  TS = procedure(X: Integer) stdcall of object;
  TR = function(X: Integer): Integer register of object;
  TP = procedure(X: Integer) pascal of object;
  TW = procedure(X: Integer) winapi of object;
  TSafe = procedure(X: Integer) safecall of object;
  TN = procedure cdecl of object;
  TF = function: Integer stdcall of object;
  TLast = procedure(X: Integer) cdecl stdcall of object;
  TAfter = procedure(X: Integer) cdecl of object; stdcall;
  TBoth = procedure(X: Integer) stdcall of object cdecl;
  TBigC = procedure(const B: TBig; const S: TSmall) cdecl of object;
  TBigR = procedure(const B: TBig; const S: TSmall) register of object;
  TBigLast = procedure(const B: TBig; const S: TSmall) register cdecl of object;

  TThing = class
    Tag: Integer;
    procedure GoC(X: Integer); cdecl;
    procedure GoS(X: Integer); stdcall;
    function GoR(X: Integer): Integer;
    procedure GoP(X: Integer); pascal;
    procedure GoSafe(X: Integer); safecall;
    procedure NoneC; cdecl;
    function TagS: Integer; stdcall;
    procedure TwoS(X: Integer); cdecl; stdcall;
    procedure BigC(const B: TBig; const S: TSmall); cdecl;
    procedure BigR(const B: TBig; const S: TSmall);
  end;

var
  GB: TBig;
  GS: TSmall;

procedure TThing.GoC(X: Integer);
begin
  WriteLn('GoC ', Tag, ' ', X);
end;

procedure TThing.GoS(X: Integer);
begin
  WriteLn('GoS ', Tag, ' ', X);
end;

function TThing.GoR(X: Integer): Integer;
begin
  Result := Tag + X;
end;

procedure TThing.GoP(X: Integer);
begin
  WriteLn('GoP ', Tag, ' ', X);
end;

procedure TThing.GoSafe(X: Integer);
begin
  WriteLn('GoSafe ', Tag, ' ', X);
end;

procedure TThing.NoneC;
begin
  WriteLn('NoneC ', Tag);
end;

function TThing.TagS: Integer;
begin
  Result := Tag * 2;
end;

procedure TThing.TwoS(X: Integer);
begin
  WriteLn('TwoS ', Tag, ' ', X);
end;

procedure TThing.BigC(const B: TBig; const S: TSmall);
begin
  GB.A := GB.A + 100;
  GS.A := GS.A + 100;
  WriteLn('BigC ', B.A, ' ', B.C, ' ', S.A, ' ', S.C);
end;

procedure TThing.BigR(const B: TBig; const S: TSmall);
begin
  GB.A := GB.A + 100;
  GS.A := GS.A + 100;
  WriteLn('BigR ', B.A, ' ', B.C, ' ', S.A, ' ', S.C);
end;

procedure Call(M: TC; X: Integer);
begin
  M(X);
end;

var
  T: TThing;
  C: TC;
  S: TS;
  R: TR;
  P: TP;
  W: TW;
  Safe: TSafe;
  N: TN;
  F: TF;
  L: TLast;
  A: TAfter;
  Both: TBoth;
  BC: TBigC;
  BR: TBigR;
  BL: TBigLast;
  V: procedure(X: Integer) cdecl of object;
begin
  T := TThing.Create;
  T.Tag := 7;
  C := T.GoC;
  S := T.GoS;
  R := T.GoR;
  P := T.GoP;
  W := T.GoS;
  Safe := T.GoSafe;
  N := T.NoneC;
  F := T.TagS;
  L := T.GoS;
  A := T.TwoS;
  Both := T.GoC;
  V := T.GoC;
  C(1);
  S(2);
  WriteLn('GoR ', R(3));
  P(4);
  W(5);
  Safe(6);
  N;
  WriteLn('TagS ', F);
  L(7);
  A(8);
  Both(9);
  V(10);
  Call(V, 11);
  Call(T.GoC, 12);
  WriteLn(Assigned(C), ' ', TMethod(C).Data = Pointer(T), ' ', TMethod(V).Data = Pointer(T));
  GB.A := 1;
  GB.C := 3;
  GS.A := 4;
  GS.C := 6;
  BC := T.BigC;
  BC(GB, GS);
  BR := T.BigR;
  BR(GB, GS);
  BL := T.BigC;
  BL(GB, GS);
  T.Free;
end.

(* Output:
GoC 7 1
GoS 7 2
GoR 10
GoP 7 4
GoS 7 5
GoSafe 7 6
NoneC 7
TagS 14
GoS 7 7
TwoS 7 8
GoC 7 9
GoC 7 10
GoC 7 11
GoC 7 12
TRUE TRUE TRUE
BigC 101 3 4 6
BigR 201 3 204 6
BigC 301 3 204 6
*)
