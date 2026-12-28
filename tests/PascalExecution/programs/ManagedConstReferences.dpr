program ManagedConstReferences;
{ A custom managed record given to a const parameter is the caller's variable at every size, as dcc64 37.0 passes it (TO-DO-PAS
  "Native Pascal: A Small Custom Managed Record Given to a const Parameter by Reference, as dcc64"; the Language Reference's
  section 16, items 368 and 311): records of 1, 2, 4 and 8 bytes with an Initialize, a Finalize or an Assign operator, a record
  and a static array holding one, each seen through the parameter's address and through the caller's variable changed while
  the routine runs, one of 3 bytes too; a plain record of 4 bytes, an empty managed record and a value parameter a copy; a
  local given; through a procedural value, a method pointer, an interface's method, a virtual method and a reference to a
  procedure; a generic routine's instances at each and at the plain record, which its template takes (TO-DO-PAS "Native
  Pascal: A Small or Empty Custom Managed Record Through a Generic Procedural Type or a Template, as dcc64";
  ManagedConstTemplates); stdcall and cdecl routines a copy at 4 bytes, as dcc64 passes them. dcc64 37.0's output, at -O0 and -O2.
  Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TSmall1 = record
    B: Byte;
    class operator Initialize(out Dest: TSmall1);
  end;

  TSmall2 = record
    W: Word;
    class operator Initialize(out Dest: TSmall2);
  end;

  TSmall4 = record
    N: Integer;
    class operator Initialize(out Dest: TSmall4);
  end;

  TSmall8 = record
    A, B: Integer;
    class operator Initialize(out Dest: TSmall8);
  end;

  TSmallF = record
    N: Integer;
    class operator Finalize(var Dest: TSmallF);
  end;

  TSmallA = record
    N: Integer;
    class operator Assign(var Dest: TSmallA; const [ref] Src: TSmallA);
  end;

  THolder = record
    S: TSmall4;
  end;

  THolder2 = record
    B: Byte;
    S: TSmall2;
  end;

  TArr = array[0..0] of TSmall4;

  TPlain4 = record
    N: Integer;
  end;

  TEmpty = record
    class operator Initialize(out Dest: TEmpty);
  end;

  TThree = record
    A, B, C: Byte;
    class operator Initialize(out Dest: TThree);
  end;

  TShowProc = procedure(const X: TSmall4);
  TShowMethod = procedure(const X: TSmall4) of object;
  TShowRef = reference to procedure(const X: TSmall4);

  IShow = interface
    procedure Show(const X: TSmall4);
  end;

  TShower = class(TInterfacedObject, IShow)
    procedure Show(const X: TSmall4);
    procedure ShowVirtual(const X: TSmall4); virtual;
  end;

  TU = class
    class procedure Show<T>(const X: T; P: Pointer); static;
    class procedure Changed<T>(const X: T; P: Pointer); static;
  end;

var
  G1: TSmall1;
  G2: TSmall2;
  G4: TSmall4;
  G8: TSmall8;
  GF: TSmallF;
  GA: TSmallA;
  GH: THolder;
  GH2: THolder2;
  GR: TArr;
  GP: TPlain4;
  GE: TEmpty;
  G3: TThree;

class operator TSmall1.Initialize(out Dest: TSmall1);
begin
  Dest.B := 0;
end;

class operator TSmall2.Initialize(out Dest: TSmall2);
begin
  Dest.W := 0;
end;

class operator TSmall4.Initialize(out Dest: TSmall4);
begin
  Dest.N := 0;
end;

class operator TSmall8.Initialize(out Dest: TSmall8);
begin
  Dest.A := 0;
  Dest.B := 0;
end;

class operator TSmallF.Finalize(var Dest: TSmallF);
begin
end;

class operator TSmallA.Assign(var Dest: TSmallA; const [ref] Src: TSmallA);
begin
  Dest.N := Src.N;
end;

procedure TShower.Show(const X: TSmall4);
begin
  WriteLn('method same ', Pointer(@X) = @G4);
end;

procedure TShower.ShowVirtual(const X: TSmall4);
begin
  WriteLn('virtual same ', Pointer(@X) = @G4);
end;

class procedure TU.Show<T>(const X: T; P: Pointer);
begin
  WriteLn('  generic same ', Pointer(@X) = P);
end;

class procedure TU.Changed<T>(const X: T; P: Pointer);
begin
  PByte(P)^ := 5;
  WriteLn('  generic sees ', PByte(@X)^);
end;

procedure Show1(const X: TSmall1);
begin
  WriteLn('small1 same ', Pointer(@X) = @G1);
  G1.B := 7;
  WriteLn('small1 sees ', X.B);
end;

procedure Show2(const X: TSmall2);
begin
  WriteLn('small2 same ', Pointer(@X) = @G2);
  G2.W := 7;
  WriteLn('small2 sees ', X.W);
end;

procedure Show4(const X: TSmall4);
begin
  WriteLn('small4 same ', Pointer(@X) = @G4);
  G4.N := 7;
  WriteLn('small4 sees ', X.N);
end;

procedure Show8(const X: TSmall8);
begin
  WriteLn('small8 same ', Pointer(@X) = @G8);
  G8.A := 7;
  WriteLn('small8 sees ', X.A);
end;

procedure ShowF(const X: TSmallF);
begin
  WriteLn('smallF same ', Pointer(@X) = @GF);
  GF.N := 7;
  WriteLn('smallF sees ', X.N);
end;

procedure ShowA(const X: TSmallA);
begin
  WriteLn('smallA same ', Pointer(@X) = @GA);
  GA.N := 7;
  WriteLn('smallA sees ', X.N);
end;

procedure ShowH(const X: THolder);
begin
  WriteLn('holder same ', Pointer(@X) = @GH);
  GH.S.N := 9;
  WriteLn('holder sees ', X.S.N);
end;

procedure ShowH2(const X: THolder2);
begin
  WriteLn('holder2 same ', Pointer(@X) = @GH2);
end;

procedure ShowR(const X: TArr);
begin
  WriteLn('array same ', Pointer(@X) = @GR);
  GR[0].N := 9;
  WriteLn('array sees ', X[0].N);
end;

procedure ShowP(const X: TPlain4);
begin
  WriteLn('plain same ', Pointer(@X) = @GP);
end;

class operator TEmpty.Initialize(out Dest: TEmpty);
begin
end;

class operator TThree.Initialize(out Dest: TThree);
begin
  Dest.A := 0;
end;

procedure ShowE(const X: TEmpty);
begin
  WriteLn('empty same ', Pointer(@X) = @GE);
end;

procedure Show3(const X: TThree);
begin
  WriteLn('three same ', Pointer(@X) = @G3);
end;

procedure ShowV(X: TSmall4);
begin
  WriteLn('value same ', Pointer(@X) = @G4);
end;

procedure ShowLocal(const X: TSmall4; P: Pointer);
begin
  WriteLn('local same ', Pointer(@X) = P);
end;

procedure Local;
var
  L: TSmall4;
begin
  ShowLocal(L, @L);
end;

procedure ShowStd(const X: TSmall4); stdcall;
begin
  WriteLn('stdcall same ', Pointer(@X) = @G4);
end;

procedure ShowCdecl(const X: TSmallF); cdecl;
begin
  WriteLn('cdecl same ', Pointer(@X) = @GF);
end;

procedure ShowPlain(const X: TSmall4);
begin
  WriteLn('through a procedural value same ', Pointer(@X) = @G4);
end;

procedure Values;
var
  P: TShowProc;
  M: TShowMethod;
  R: TShowRef;
  I: IShow;
  S: TShower;
begin
  P := ShowPlain;
  P(G4);
  S := TShower.Create;
  I := S;
  I.Show(G4);
  S.ShowVirtual(G4);
  M := S.Show;
  M(G4);
  R := procedure(const X: TSmall4) begin WriteLn('anonymous same ', Pointer(@X) = @G4); end;
  R(G4);
  I := nil;
end;

begin
  Show1(G1);
  Show2(G2);
  Show4(G4);
  Show8(G8);
  ShowF(GF);
  ShowA(GA);
  ShowH(GH);
  ShowH2(GH2);
  ShowR(GR);
  ShowP(GP);
  ShowE(GE);
  Show3(G3);
  ShowV(G4);
  Local;
  ShowStd(G4);
  ShowCdecl(GF);
  Values;
  TU.Show<TSmall1>(G1, @G1);
  TU.Show<TSmall2>(G2, @G2);
  TU.Show<TSmall4>(G4, @G4);
  TU.Show<TSmall8>(G8, @G8);
  TU.Show<TSmallF>(GF, @GF);
  TU.Show<THolder>(GH, @GH);
  TU.Show<THolder2>(GH2, @GH2);
  TU.Show<TArr>(GR, @GR);
  TU.Show<TPlain4>(GP, @GP);
  TU.Changed<TSmall1>(G1, @G1);
  TU.Changed<TSmall4>(G4, @G4);
  TU.Changed<THolder>(GH, @GH);
  TU.Changed<TPlain4>(GP, @GP);
  WriteLn('sizes ', SizeOf(TSmall1), ' ', SizeOf(TSmall2), ' ', SizeOf(TSmall4), ' ', SizeOf(TSmall8), ' ', SizeOf(THolder2));
end.

(* Output:
small1 same TRUE
small1 sees 7
small2 same TRUE
small2 sees 7
small4 same TRUE
small4 sees 7
small8 same TRUE
small8 sees 7
smallF same TRUE
smallF sees 7
smallA same TRUE
smallA sees 7
holder same TRUE
holder sees 9
holder2 same TRUE
array same TRUE
array sees 9
plain same FALSE
empty same FALSE
three same TRUE
value same FALSE
local same TRUE
stdcall same FALSE
cdecl same FALSE
through a procedural value same TRUE
method same TRUE
virtual same TRUE
method same TRUE
anonymous same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same FALSE
  generic sees 5
  generic sees 5
  generic sees 5
  generic sees 0
sizes 1 2 4 8 4
*)
