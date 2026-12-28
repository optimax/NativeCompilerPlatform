program ManagedConstTemplates;
{ A custom managed record given to a const parameter of a type parameter, through templates and generic procedural types, is
  the caller's variable at every size but 0 and a copy at 0, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Small or Empty
  Custom Managed Record Through a Generic Procedural Type or a Template, as dcc64"; the Language Reference's section 16, items
  343 and 311; Documents/architecture/generics-v1-draft.md, section 12.10, item 9): ManagedConstReferences' kinds given to generic
  routines npas lowers once as templates (records of 1, 2, 4 and 8 bytes with an Initialize, a Finalize or an Assign operator, a
  record and a static array holding one, one of 3 bytes, a plain record of 4 bytes and an empty managed record), each seen
  through the parameter's address and through the caller's variable changed while the routine runs; routines, an anonymous
  method, a method and a generic method given to System.Generics.Defaults' TComparison<T> at records of 1, 2 and 4 bytes, a
  record holding one and an empty managed record, called through the value and through a template; a generic method named as a
  method pointer of a generic type, in code that is not generic and in a template, and a template taking its code. dcc64 37.0's
  output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Defaults;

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

  TShow<T> = procedure(const X: T) of object;

  TWatcher = class
    Tag: string;
    procedure Show<T>(const X: T);
    function Compare<T>(const L, R: T): Integer;
    function Compare4(const L, R: TSmall4): Integer;
  end;

  TU = class
    class procedure Show<T>(const X: T; P: Pointer); static;
    class procedure Changed<T>(const X: T; P: Pointer); static;
    class function Pick<T>(const A, B: T; const Cmp: TComparison<T>): Integer; static;
    class procedure Made<T>(W: TWatcher; const X: T); static;
    class function Code<T>(const K: TShow<T>): Pointer; static;
  end;

var
  Watched: Pointer;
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

class operator TEmpty.Initialize(out Dest: TEmpty);
begin
end;

class operator TThree.Initialize(out Dest: TThree);
begin
  Dest.A := 0;
end;

procedure TWatcher.Show<T>(const X: T);
begin
  WriteLn('  ', Tag, ' method same ', Pointer(@X) = Watched);
end;

function TWatcher.Compare<T>(const L, R: T): Integer;
begin
  WriteLn('  ', Tag, ' compare same ', Pointer(@L) = Watched);
  Result := SizeOf(T);
end;

function TWatcher.Compare4(const L, R: TSmall4): Integer;
begin
  WriteLn('  ', Tag, ' compare4 same ', Pointer(@L) = Watched);
  Result := 4;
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

class function TU.Pick<T>(const A, B: T; const Cmp: TComparison<T>): Integer;
begin
  WriteLn('  pick same ', Pointer(@A) = Watched);
  Result := Cmp(A, B);
end;

class procedure TU.Made<T>(W: TWatcher; const X: T);
var
  K: TShow<T>;
begin
  K := W.Show<T>;
  K(X);
end;

class function TU.Code<T>(const K: TShow<T>): Pointer;
begin
  Result := TMethod(K).Code;
end;

function Cmp1(const L, R: TSmall1): Integer;
begin
  WriteLn('  routine1 same ', Pointer(@L) = Watched);
  Result := 1;
end;

function Cmp2(const L, R: TSmall2): Integer;
begin
  WriteLn('  routine2 same ', Pointer(@L) = Watched);
  Result := 2;
end;

function Cmp4(const L, R: TSmall4): Integer;
begin
  WriteLn('  routine4 same ', Pointer(@L) = Watched);
  G4.N := 7;
  WriteLn('  routine4 sees ', L.N);
  Result := 4;
end;

function CmpH(const L, R: THolder): Integer;
begin
  WriteLn('  holder same ', Pointer(@L) = Watched);
  Result := 4;
end;

function CmpE(const L, R: TEmpty): Integer;
begin
  WriteLn('  empty same ', Pointer(@L) = Watched);
  Result := 0;
end;

procedure Templates;
begin
  WriteLn('templates');
  TU.Show<TSmall1>(G1, @G1);
  TU.Show<TSmall2>(G2, @G2);
  TU.Show<TSmall4>(G4, @G4);
  TU.Show<TSmall8>(G8, @G8);
  TU.Show<TSmallF>(GF, @GF);
  TU.Show<TSmallA>(GA, @GA);
  TU.Show<THolder>(GH, @GH);
  TU.Show<THolder2>(GH2, @GH2);
  TU.Show<TArr>(GR, @GR);
  TU.Show<TPlain4>(GP, @GP);
  TU.Show<TEmpty>(GE, @GE);
  TU.Show<TThree>(G3, @G3);
  TU.Changed<TSmall1>(G1, @G1);
  TU.Changed<TSmall2>(G2, @G2);
  TU.Changed<TSmall4>(G4, @G4);
  TU.Changed<THolder>(GH, @GH);
  TU.Changed<TArr>(GR, @GR);
  TU.Changed<TPlain4>(GP, @GP);
end;

procedure Comparisons;
var
  C1: TComparison<TSmall1>;
  C2: TComparison<TSmall2>;
  C4: TComparison<TSmall4>;
  CH: TComparison<THolder>;
  CE: TComparison<TEmpty>;
  W: TWatcher;
begin
  WriteLn('comparisons');
  W := TWatcher.Create;
  W.Tag := 'w';
  C1 := Cmp1;
  C2 := Cmp2;
  C4 := Cmp4;
  CH := CmpH;
  CE := CmpE;
  Watched := @G1;
  WriteLn(C1(G1, G1));
  Watched := @G2;
  WriteLn(C2(G2, G2));
  Watched := @G4;
  G4.N := 0;
  WriteLn(C4(G4, G4));
  Watched := @GH;
  WriteLn(CH(GH, GH));
  Watched := @GE;
  WriteLn(CE(GE, GE));
  Watched := @G4;
  C4 := function(const L, R: TSmall4): Integer
    begin
      WriteLn('  anonymous same ', Pointer(@L) = Watched);
      Result := 40;
    end;
  WriteLn(C4(G4, G4));
  C4 := W.Compare4;
  WriteLn(C4(G4, G4));
  C4 := W.Compare<TSmall4>;
  WriteLn(C4(G4, G4));
  Watched := @G1;
  C1 := W.Compare<TSmall1>;
  WriteLn(C1(G1, G1));
  Watched := @GE;
  CE := W.Compare<TEmpty>;
  WriteLn(CE(GE, GE));
  W.Free;
end;

procedure Picks;
var
  W: TWatcher;
begin
  WriteLn('picks');
  W := TWatcher.Create;
  W.Tag := 'p';
  Watched := @G1;
  WriteLn(TU.Pick<TSmall1>(G1, G1, Cmp1));
  Watched := @G2;
  WriteLn(TU.Pick<TSmall2>(G2, G2, Cmp2));
  Watched := @G4;
  G4.N := 0;
  WriteLn(TU.Pick<TSmall4>(G4, G4, Cmp4));
  Watched := @GH;
  WriteLn(TU.Pick<THolder>(GH, GH, CmpH));
  Watched := @GE;
  WriteLn(TU.Pick<TEmpty>(GE, GE, CmpE));
  Watched := @G4;
  WriteLn(TU.Pick<TSmall4>(G4, G4, W.Compare<TSmall4>));
  WriteLn(TU.Pick<TSmall4>(G4, G4,
    function(const L, R: TSmall4): Integer
    begin
      WriteLn('  anonymous same ', Pointer(@L) = Watched);
      Result := 41;
    end));
  W.Free;
end;

procedure Methods;
var
  W: TWatcher;
  K1: TShow<TSmall1>;
  K2: TShow<TSmall2>;
  K4: TShow<TSmall4>;
  KH: TShow<THolder>;
  KE: TShow<TEmpty>;
begin
  WriteLn('methods');
  W := TWatcher.Create;
  W.Tag := 'm';
  K1 := W.Show<TSmall1>;
  K2 := W.Show<TSmall2>;
  K4 := W.Show<TSmall4>;
  KH := W.Show<THolder>;
  KE := W.Show<TEmpty>;
  Watched := @G1;
  K1(G1);
  TU.Made<TSmall1>(W, G1);
  Watched := @G2;
  K2(G2);
  TU.Made<TSmall2>(W, G2);
  Watched := @G4;
  K4(G4);
  TU.Made<TSmall4>(W, G4);
  Watched := @GH;
  KH(GH);
  TU.Made<THolder>(W, GH);
  Watched := @GE;
  KE(GE);
  TU.Made<TEmpty>(W, GE);
  WriteLn('  code ', TU.Code<TSmall4>(K4) = TMethod(K4).Code, ' ', TU.Code<TEmpty>(KE) = TMethod(KE).Code);
  W.Free;
end;

begin
  Templates;
  Comparisons;
  Picks;
  Methods;
end.

(* Output:
templates
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same TRUE
  generic same FALSE
  generic same FALSE
  generic same TRUE
  generic sees 5
  generic sees 5
  generic sees 5
  generic sees 5
  generic sees 5
  generic sees 0
comparisons
  routine1 same TRUE
1
  routine2 same TRUE
2
  routine4 same TRUE
  routine4 sees 7
4
  holder same TRUE
4
  empty same FALSE
0
  anonymous same TRUE
40
  w compare4 same TRUE
4
  w compare same TRUE
4
  w compare same TRUE
1
  w compare same FALSE
0
picks
  pick same TRUE
  routine1 same TRUE
1
  pick same TRUE
  routine2 same TRUE
2
  pick same TRUE
  routine4 same TRUE
  routine4 sees 7
4
  pick same TRUE
  holder same TRUE
4
  pick same FALSE
  empty same FALSE
0
  pick same TRUE
  p compare same TRUE
4
  pick same TRUE
  anonymous same TRUE
41
methods
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same TRUE
  m method same FALSE
  m method same FALSE
  code TRUE TRUE
*)
