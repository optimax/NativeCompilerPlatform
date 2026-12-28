program RecordTextOperands;

{ A record's value beside a long string in + or a comparison that the record's class operator Implicit converts to
  text, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Long String Joined With a Record That Converts to Text by
  Implicit, as dcc64"): the record converted to the string's kind (a string, an AnsiString beside any byte string, a
  WideString) by the operator an assignment to that type takes, of records converting to string, AnsiString,
  WideString, ShortString, Char, UTF8String, RawByteString, an AnsiString(1251), PChar or Variant, and of records with
  two conversions; then joined or compared as two strings of those types (U + R of a UTF8String a string, RB + R of a
  RawByteString an AnsiString's bytes). The conversion is a call, made before the expression reads the string (G := G
  + X reads G after X's conversion changed it). A generic record's own value in its body (S + Self) and its instances'
  in a generic class's are converted alike. The result's type is shown by VarType of a Variant given it (258 a string,
  256 a byte string, 8 a WideString). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TA1251 = type AnsiString(1251);

  TR = record
    V: string;
    class operator Implicit(const A: TR): string;
  end;

  TRA = record
    V: AnsiString;
    class operator Implicit(const A: TRA): AnsiString;
  end;

  TRW = record
    V: WideString;
    class operator Implicit(const A: TRW): WideString;
  end;

  TRS = record
    V: ShortString;
    class operator Implicit(const A: TRS): ShortString;
  end;

  TRC = record
    V: Char;
    class operator Implicit(const A: TRC): Char;
  end;

  TRU = record
    V: UTF8String;
    class operator Implicit(const A: TRU): UTF8String;
  end;

  TRB = record
    V: RawByteString;
    class operator Implicit(const A: TRB): RawByteString;
  end;

  TR1 = record
    V: TA1251;
    class operator Implicit(const A: TR1): TA1251;
  end;

  TRP = record
    V: string;
    class operator Implicit(const A: TRP): PChar;
  end;

  TRV = record
    V: string;
    class operator Implicit(const A: TRV): Variant;
  end;

  TR2 = record
    V: string;
    class operator Implicit(const A: TR2): string;
    class operator Implicit(const A: TR2): Integer;
  end;

  TR3 = record
    V: string;
    class operator Implicit(const A: TR3): string;
    class operator Implicit(const A: TR3): AnsiString;
  end;

  TR4 = record
    V: string;
    class operator Implicit(const A: TR4): AnsiString;
    class operator Implicit(const A: TR4): WideString;
  end;

  TR5 = record
    V: string;
    class operator Implicit(const A: TR5): WideString;
    class operator Implicit(const A: TR5): string;
  end;

  TRM = record
    V: string;
    class operator Implicit(const A: TRM): string;
    class operator Implicit(const A: string): TRM;
  end;

  TX = record
    V: string;
    class operator Implicit(const A: TX): string;
  end;

  TBox<T> = record
    V: string;
    class operator Implicit(const B: TBox<T>): string;
    function Joined(const S: string): string;
    function JoinedClosed(const S: string): string;
  end;

  TUse<T> = class
    class function Join(const S: string; const B: TBox<T>): string;
    class function Compared(const S: string; const B: TBox<T>): Boolean;
  end;

var
  G: string;
  GA: AnsiString;

class operator TR.Implicit(const A: TR): string;
begin
  Write('[TR ', A.V, ']');
  Result := A.V;
end;

class operator TRA.Implicit(const A: TRA): AnsiString;
begin
  Write('[TRA ', A.V, ']');
  Result := A.V;
end;

class operator TRW.Implicit(const A: TRW): WideString;
begin
  Write('[TRW ', A.V, ']');
  Result := A.V;
end;

class operator TRS.Implicit(const A: TRS): ShortString;
begin
  Write('[TRS ', A.V, ']');
  Result := A.V;
end;

class operator TRC.Implicit(const A: TRC): Char;
begin
  Write('[TRC ', A.V, ']');
  Result := A.V;
end;

class operator TRU.Implicit(const A: TRU): UTF8String;
begin
  Write('[TRU ', A.V, ']');
  Result := A.V;
end;

class operator TRB.Implicit(const A: TRB): RawByteString;
begin
  Write('[TRB]');
  Result := A.V;
end;

class operator TR1.Implicit(const A: TR1): TA1251;
begin
  Write('[TR1]');
  Result := A.V;
end;

class operator TRP.Implicit(const A: TRP): PChar;
begin
  Write('[TRP]');
  Result := PChar(A.V);
end;

class operator TRV.Implicit(const A: TRV): Variant;
begin
  Write('[TRV]');
  Result := A.V;
end;

class operator TR2.Implicit(const A: TR2): string;
begin
  Write('[TR2 s]');
  Result := A.V;
end;

class operator TR2.Implicit(const A: TR2): Integer;
begin
  Write('[TR2 i]');
  Result := Length(A.V);
end;

class operator TR3.Implicit(const A: TR3): string;
begin
  Write('[TR3 s]');
  Result := A.V;
end;

class operator TR3.Implicit(const A: TR3): AnsiString;
begin
  Write('[TR3 a]');
  Result := AnsiString(A.V);
end;

class operator TR4.Implicit(const A: TR4): AnsiString;
begin
  Write('[TR4 a]');
  Result := AnsiString(A.V);
end;

class operator TR4.Implicit(const A: TR4): WideString;
begin
  Write('[TR4 w]');
  Result := A.V;
end;

class operator TR5.Implicit(const A: TR5): WideString;
begin
  Write('[TR5 w]');
  Result := A.V;
end;

class operator TR5.Implicit(const A: TR5): string;
begin
  Write('[TR5 s]');
  Result := A.V;
end;

class operator TRM.Implicit(const A: TRM): string;
begin
  Write('[TRM s]');
  Result := A.V;
end;

class operator TRM.Implicit(const A: string): TRM;
begin
  Write('[TRM from]');
  Result.V := A;
end;

class operator TX.Implicit(const A: TX): string;
begin
  G := G + '!';
  GA := GA + '!';
  Write('[TX ', A.V, ']');
  Result := A.V;
end;

class operator TBox<T>.Implicit(const B: TBox<T>): string;
begin
  Write('[TBox]');
  Result := B.V;
end;

function TBox<T>.Joined(const S: string): string;
begin
  Result := S + Self;
end;

function TBox<T>.JoinedClosed(const S: string): string;
var
  I: TBox<Integer>;
begin
  I.V := 'i';
  Result := S + I + Self;
end;

class function TUse<T>.Join(const S: string; const B: TBox<T>): string;
begin
  Result := B + S;
end;

class function TUse<T>.Compared(const S: string; const B: TBox<T>): Boolean;
begin
  Result := S = B;
end;

procedure Show(const Name: string; const V: Variant);
begin
  WriteLn(' ', Name, ' ', VarType(V), ' ', VarToStr(V));
end;

function F: string;
begin
  G := G + '?';
  Write('[F]');
  Result := 'f';
end;

function MakeX: TX;
begin
  Write('[MakeX]');
  Result.V := 'm';
end;

const
  TC: string = 'tc';
  K = 'kk';

var
  S, S2: string;
  A: AnsiString;
  W: WideString;
  U: UTF8String;
  RB: RawByteString;
  A1: TA1251;
  R: TR;
  RA: TRA;
  RW: TRW;
  RS: TRS;
  RC: TRC;
  RU: TRU;
  RBR: TRB;
  R1: TR1;
  RP: TRP;
  RV: TRV;
  R2: TR2;
  R3: TR3;
  R4: TR4;
  R5: TR5;
  RM: TRM;
  X: TX;
  BB: TBox<Byte>;
  BS: TBox<string>;
  V: Variant;
  B: Boolean;
begin
  try
    S := 's'; A := 'a'; W := 'w'; U := 'u'; RB := 'rb'; A1 := 'a1';
    R.V := 'r'; RA.V := 'ra'; RW.V := 'rw'; RS.V := 'rs'; RC.V := 'c'; RU.V := 'ru'; RBR.V := 'rb'; R1.V := 'r1';
    RP.V := 'p'; RV.V := 'v'; R2.V := 'r2'; R3.V := 'r3'; R4.V := 'r4'; R5.V := 'r5'; RM.V := 'rm'; X.V := 'x';
    WriteLn('-- joined with a string, an AnsiString, a WideString and a UTF8String');
    V := S + R; Show('S + R', V);
    V := R + S; Show('R + S', V);
    V := S + R + S; Show('S + R + S', V);
    V := A + R; Show('A + R', V);
    V := R + A; Show('R + A', V);
    V := W + R; Show('W + R', V);
    V := R + W; Show('R + W', V);
    V := U + R; Show('U + R', V);
    V := R + 'kk'; Show('R + ''kk''', V);
    V := K + R; Show('K + R', V);
    V := TC + R; Show('TC + R', V);
    WriteLn('-- an Implicit to each string type');
    V := S + RA; Show('S + RA', V);
    V := A + RA; Show('A + RA', V);
    V := RA + A; Show('RA + A', V);
    V := W + RA; Show('W + RA', V);
    V := S + RW; Show('S + RW', V);
    V := A + RW; Show('A + RW', V);
    V := W + RW; Show('W + RW', V);
    V := S + RS; Show('S + RS', V);
    V := A + RS; Show('A + RS', V);
    V := S + RC; Show('S + RC', V);
    V := A + RC; Show('A + RC', V);
    V := S + RU; Show('S + RU', V);
    V := A + RU; Show('A + RU', V);
    V := U + RU; Show('U + RU', V);
    V := RB + RU; Show('RB + RU', V);
    V := S + RBR; Show('S + RBR', V);
    V := A + RBR; Show('A + RBR', V);
    V := RB + RBR; Show('RB + RBR', V);
    V := A + R1; Show('A + R1', V);
    V := A1 + R1; Show('A1 + R1', V);
    V := S + R1; Show('S + R1', V);
    V := S + RP; Show('S + RP', V);
    V := S + RV; Show('S + RV', V);
    WriteLn('-- byte strings of other code pages');
    V := RB + R; Show('RB + R', V);
    V := R + RB; Show('R + RB', V);
    V := A1 + R; Show('A1 + R', V);
    V := R + A1; Show('R + A1', V);
    WriteLn('-- records with two conversions');
    V := S + R2; Show('S + R2', V);
    V := S + R3; Show('S + R3', V);
    V := A + R3; Show('A + R3', V);
    V := W + R3; Show('W + R3', V);
    V := S + R4; Show('S + R4', V);
    V := A + R4; Show('A + R4', V);
    V := W + R4; Show('W + R4', V);
    V := S + R5; Show('S + R5', V);
    V := W + R5; Show('W + R5', V);
    V := S + RM; Show('S + RM', V);
    WriteLn('-- calls and joins as operands');
    V := F + R; Show('F + R', V);
    V := R + F; Show('R + F', V);
    V := S + MakeX; Show('S + MakeX', V);
    V := (S + S) + R; Show('(S + S) + R', V);
    V := R + (S + S); Show('R + (S + S)', V);
    WriteLn('-- compared');
    B := S = R; WriteLn(' S = R ', B);
    B := R = S; WriteLn(' R = S ', B);
    B := S < R; WriteLn(' S < R ', B);
    B := S <> R; WriteLn(' S <> R ', B);
    B := R >= S; WriteLn(' R >= S ', B);
    B := A = R; WriteLn(' A = R ', B);
    B := S = RA; WriteLn(' S = RA ', B);
    B := W = R; WriteLn(' W = R ', B);
    S := 'r'; B := S = R; WriteLn(' S = R ', B);
    A := 'ra'; B := A = RA; WriteLn(' A = RA ', B);
    A := 'b'; B := A > R; WriteLn(' A > R ', B);
    WriteLn('-- assigned to the string itself');
    S := 's'; S := S + R; WriteLn(' S := S + R ', S);
    S := 's'; S := R + S; WriteLn(' S := R + S ', S);
    A := 'a'; A := A + R; WriteLn(' A := A + R ', A);
    W := 'w'; W := W + R; WriteLn(' W := W + R ', W);
    WriteLn('-- the conversion before the string is read');
    G := 'g'; G := G + X; WriteLn(' G := G + X ', G);
    G := 'g'; G := X + G; WriteLn(' G := X + G ', G);
    G := 'g'; S2 := G + X; WriteLn(' S2 := G + X ', S2, ' ', G);
    G := 'g'; S2 := X + G; WriteLn(' S2 := X + G ', S2, ' ', G);
    G := 'g'; G := G + F; WriteLn(' G := G + F ', G);
    G := 'g'; G := G + X + G; WriteLn(' G := G + X + G ', G);
    G := 'g'; G := G + G + X; WriteLn(' G := G + G + X ', G);
    G := 'g'; G := X + G + X; WriteLn(' G := X + G + X ', G);
    GA := 'ga'; GA := GA + X; WriteLn(' GA := GA + X ', GA);
    GA := 'ga'; GA := X + GA; WriteLn(' GA := X + GA ', GA);
    G := 'x'; B := G = X; WriteLn(' G = X ', B, ' ', G);
    G := 'x!'; B := G = X; WriteLn(' G = X ', B, ' ', G);
    G := 'g'; WriteLn(' WriteLn(G + X) ', G + X);
    WriteLn('-- generic bodies');
    BB.V := 'b'; BS.V := 'bs';
    WriteLn(' ', BB.Joined('s'), ' ', BS.Joined('s'));
    WriteLn(' ', BB.JoinedClosed('s'));
    WriteLn(' ', TUse<Byte>.Join('s', BB), ' ', TUse<string>.Join('s', BS));
    WriteLn(' ', TUse<Byte>.Compared('b', BB), ' ', TUse<string>.Compared('b', BS));
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- joined with a string, an AnsiString, a WideString and a UTF8String
[TR r] S + R 258 sr
[TR r] R + S 258 rs
[TR r] S + R + S 258 srs
[TR r] A + R 256 ar
[TR r] R + A 256 ra
[TR r] W + R 8 wr
[TR r] R + W 8 rw
[TR r] U + R 258 ur
[TR r] R + 'kk' 258 rkk
[TR r] K + R 258 kkr
[TR r] TC + R 258 tcr
-- an Implicit to each string type
[TRA ra] S + RA 258 sra
[TRA ra] A + RA 256 ara
[TRA ra] RA + A 256 raa
[TRA ra] W + RA 8 wra
[TRW rw] S + RW 258 srw
[TRW rw] A + RW 256 arw
[TRW rw] W + RW 8 wrw
[TRS rs] S + RS 258 srs
[TRS rs] A + RS 256 ars
[TRC c] S + RC 258 sc
[TRC c] A + RC 256 ac
[TRU ru] S + RU 258 sru
[TRU ru] A + RU 256 aru
[TRU ru] U + RU 258 uru
[TRU ru] RB + RU 256 rbru
[TRB] S + RBR 258 srb
[TRB] A + RBR 256 arb
[TRB] RB + RBR 256 rbrb
[TR1] A + R1 256 ar1
[TR1] A1 + R1 258 a1r1
[TR1] S + R1 258 sr1
[TRP] S + RP 258 sp
[TRV] S + RV 258 sv
-- byte strings of other code pages
[TR r] RB + R 256 rbr
[TR r] R + RB 256 rrb
[TR r] A1 + R 258 a1r
[TR r] R + A1 258 ra1
-- records with two conversions
[TR2 s] S + R2 258 sr2
[TR3 s] S + R3 258 sr3
[TR3 a] A + R3 256 ar3
[TR3 s] W + R3 8 wr3
[TR4 w] S + R4 258 sr4
[TR4 a] A + R4 256 ar4
[TR4 w] W + R4 8 wr4
[TR5 s] S + R5 258 sr5
[TR5 w] W + R5 8 wr5
[TRM s] S + RM 258 srm
-- calls and joins as operands
[F][TR r] F + R 258 fr
[TR r][F] R + F 258 rf
[MakeX][TX m] S + MakeX 258 sm
[TR r] (S + S) + R 258 ssr
[TR r] R + (S + S) 258 rss
-- compared
[TR r] S = R FALSE
[TR r] R = S FALSE
[TR r] S < R FALSE
[TR r] S <> R TRUE
[TR r] R >= S FALSE
[TR r] A = R FALSE
[TRA ra] S = RA FALSE
[TR r] W = R FALSE
[TR r] S = R TRUE
[TRA ra] A = RA TRUE
[TR r] A > R FALSE
-- assigned to the string itself
[TR r] S := S + R sr
[TR r] S := R + S rs
[TR r] A := A + R ar
[TR r] W := W + R wr
-- the conversion before the string is read
[TX x] G := G + X g!x
[TX x] G := X + G xg!
[TX x] S2 := G + X g!x g!
[TX x] S2 := X + G xg! g!
[F] G := G + F g?f
[TX x] G := G + X + G g!xg!
[TX x] G := G + G + X g!g!x
[TX x][TX x] G := X + G + X xg!!x
[TX x] GA := GA + X ga!x
[TX x] GA := X + GA xga!
[TX x] G = X FALSE x!
[TX x] G = X FALSE x!!
 WriteLn(G + X) [TX x]g!x
-- generic bodies
 [TBox]sb [TBox]sbs
 [TBox][TBox]sib
 [TBox]bs [TBox]bss
 [TBox]TRUE [TBox]FALSE
*)
