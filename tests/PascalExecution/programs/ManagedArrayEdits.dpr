program ManagedArrayEdits;
{ A dynamic array of custom managed records joined, inserted into, deleted from and copied as dcc64 37.0 does it
  (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as dcc64"; Lowerer.Arrays.cs'
  templates): C := A + B gives C A's array, its old elements finalized first, then appends B's elements, A's assigned
  into a new array without being initialized where A is shared; A := A + B appends in place where nothing else holds A;
  where C holds B's array, a new array of both, all initialized, then assigned; of three operands, A grown in place where
  it is the first and no other holds its array, else a new array; Insert and Delete of an array that nothing else holds
  in place, its elements moved by Assign, Insert(A, A, I) from the array as it is after growing, the last first; Delete
  of a shared array makes it the variable's own first, whatever it deletes; Copy assigns without initializing. Each line
  is what the operators did, I for Initialize, F for Finalize and A for Assign, the record's serial number after it and
  its text, then the arrays' elements. Arrays of integers show where an array stays the same. Written for these checks;
  dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Log: string;
  Serial: Integer;

procedure Note(const S: string);
begin
  Log := Log + ' ' + S;
end;

type
  TR = record
    N: Integer;
    S: string;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
  end;

  TInts = array of Integer;

class operator TR.Initialize(out R: TR);
begin
  Inc(Serial);
  R.N := Serial;
  R.S := '';
  Note('I' + IntToStr(R.N));
end;

class operator TR.Finalize(var R: TR);
begin
  Note('F' + IntToStr(R.N) + R.S);
end;

class operator TR.Assign(var Dest: TR; const [ref] Src: TR);
begin
  Note('A' + IntToStr(Dest.N) + '=' + IntToStr(Src.N) + Src.S);
  Dest.S := Src.S;
end;

procedure Line(const What: string);
begin
  WriteLn(What, ':', Log);
  Log := '';
end;

function Show(const A: TArray<TR>): string;
var
  I: Integer;
begin
  Result := '[';
  for I := 0 to High(A) do
    Result := Result + IntToStr(A[I].N) + A[I].S + ' ';
  Result := Result + ']';
end;

procedure Fill(var A: TArray<TR>; const Tag: string; N: Integer);
var
  I: Integer;
begin
  A := nil;
  SetLength(A, N);
  for I := 0 to N - 1 do
    A[I].S := Tag + IntToStr(I);
end;

procedure Take(const A: TArray<TR>);
begin
  Note('take' + IntToStr(Length(A)));
end;

{ A join given to a parameter, in a routine of its own: dcc64 keeps the array until the routine ends, npas until the
  statement does. }
procedure TakeTwo(const A, B: TArray<TR>);
begin
  Take(A + B);
end;

procedure TakeThree(const A, B, D: TArray<TR>);
begin
  Take(A + B + D);
end;

procedure Joins;
var
  A, B, C, D, E, H: TArray<TR>;
  X: TR;
begin
  X.S := 'x';
  Fill(A, 'a', 2);
  Fill(B, 'b', 2);
  Line('setup');
  C := A + B;
  Line('nil C := A + B');
  WriteLn(Show(C));
  C := A + B;
  Line('unique C := A + B');
  H := C;
  C := A + B;
  Line('shared C := A + B');
  H := nil;
  Line('old C released');
  A := A + B;
  Line('unique A := A + B');
  WriteLn(Show(A));
  H := A;
  A := A + B;
  Line('shared A := A + B');
  WriteLn(Show(A), Show(H));
  H := nil;
  Line('H released');
  Fill(A, 'a', 2);
  Line('A made');
  A := B + A;
  Line('A := B + A');
  WriteLn(Show(A));
  Fill(A, 'a', 2);
  Line('A made');
  A := A + A;
  Line('unique A := A + A');
  WriteLn(Show(A));
  Fill(A, 'a', 2);
  Line('A made');
  H := A;
  A := A + A;
  Line('shared A := A + A');
  WriteLn(Show(A), Show(H));
  H := nil;
  Line('H released');
  Fill(H, 'h', 1);
  H := B;
  Line('H := B');
  H := A + B;
  Line('H := A + B, H holding B');
  Fill(C, 'c', 1);
  Line('C made');
  C := B + B;
  Line('C := B + B');
  Fill(A, 'a', 2);
  Fill(D, 'd', 1);
  Line('A, D made');
  C := A + B + D;
  Line('C := A + B + D');
  WriteLn(Show(C));
  A := A + B + D;
  Line('unique A := A + B + D');
  WriteLn(Show(A));
  H := A;
  A := Concat(A, B, D);
  Line('shared A := Concat(A, B, D)');
  H := nil;
  Line('H released');
  A := A + D + A;
  Line('A := A + D + A');
  A := B + A + D;
  Line('A := B + A + D');
  Fill(A, 'a', 2);
  Line('A made');
  C := A + E;
  Line('C := A + E');
  WriteLn(Show(C), ' ', Pointer(C) = Pointer(A));
  C := E + A;
  Line('C := E + A');
  WriteLn(Show(C), ' ', Pointer(C) = Pointer(A));
  C := Concat(A, B);
  Line('C := Concat(A, B)');
  A := A + [X];
  Line('A := A + [X]');
  WriteLn(Show(A));
  A := [X] + A;
  Line('A := [X] + A');
  WriteLn(Show(A));
  TakeTwo(A, B);
  Line('Take(A + B)');
  TakeThree(A, B, D);
  Line('Take(A + B + D)');
  C := nil;
  E := nil;
  A := nil;
  Line('C, E, A nil');
  A := A + B + B;
  Line('nil A := A + B + B');
  WriteLn(Show(A));
end;

procedure Inserts;
var
  A, B, C, H: TArray<TR>;
  X, Y: TR;
begin
  X.S := 'x';
  Y.S := 'y';
  Fill(A, 'a', 3);
  Fill(B, 'b', 2);
  Line('setup');
  Insert(B, A, 1);
  Line('unique Insert(B, A, 1)');
  WriteLn(Show(A));
  Fill(A, 'a', 3);
  Line('A made');
  H := A;
  Insert(X, A, 1);
  Line('shared Insert(X, A, 1)');
  WriteLn(Show(A), Show(H));
  H := nil;
  Line('H released');
  Fill(A, 'a', 3);
  Line('A made');
  Insert([X, Y], A, 3);
  Line('Insert([X, Y], A, 3)');
  WriteLn(Show(A));
  Fill(A, 'a', 2);
  Line('A made');
  Insert(X, A, 7);
  Line('Insert(X, A, 7)');
  Insert(X, A, -2);
  Line('Insert(X, A, -2)');
  WriteLn(Show(A));
  A := nil;
  Line('A nil');
  Insert(X, A, 0);
  Line('nil Insert(X, A, 0)');
  A := nil;
  Line('A nil');
  Insert(B, A, 0);
  Line('nil Insert(B, A, 0)');
  WriteLn(Pointer(A) = Pointer(B));
  Fill(A, 'a', 2);
  Line('A made');
  Insert(C, A, 1);
  Line('Insert(nil, A, 1)');
  Insert(A, A, 1);
  Line('Insert(A, A, 1)');
  WriteLn(Show(A));
  Fill(A, 'a', 2);
  Line('A made');
  Insert(A, A, 0);
  Line('Insert(A, A, 0)');
  WriteLn(Show(A));
  Fill(A, 'a', 2);
  Line('A made');
  H := A;
  Insert(A, A, 2);
  Line('shared Insert(A, A, 2)');
  WriteLn(Show(A), Show(H));
  H := nil;
  Line('H released');
  Fill(A, 'a', 2);
  Line('A made');
  B := A;
  Insert(B, A, 1);
  Line('Insert(B, A, 1), B holding A');
  WriteLn(Show(A), Show(B));
  B := nil;
  Line('B nil');
end;

procedure Deletes;
var
  A, C, H: TArray<TR>;
begin
  Fill(A, 'a', 5);
  Line('A made');
  Delete(A, 1, 2);
  Line('unique Delete(A, 1, 2)');
  WriteLn(Show(A));
  H := A;
  Delete(A, 0, 1);
  Line('shared Delete(A, 0, 1)');
  WriteLn(Show(A), Show(H));
  H := nil;
  Line('H released');
  Fill(A, 'a', 4);
  Line('A made');
  Delete(A, 2, 9);
  Line('Delete(A, 2, 9)');
  Delete(A, 5, 1);
  Line('Delete(A, 5, 1)');
  Delete(A, -1, 1);
  Line('Delete(A, -1, 1)');
  Delete(A, 0, 0);
  Line('Delete(A, 0, 0)');
  Delete(A, 0, 2);
  Line('Delete(A, 0, 2)');
  WriteLn(Length(A), ' ', Pointer(A) = nil);
  Fill(A, 'a', 3);
  Line('A made');
  H := A;
  Delete(A, 5, 1);
  Line('shared Delete(A, 5, 1)');
  WriteLn(Pointer(A) = Pointer(H));
  H := nil;
  Line('H released');
  Fill(C, 'c', 2);
  Line('C made');
  C := Copy(A, 1, 2);
  Line('unique C := Copy(A, 1, 2)');
  C := Copy(A);
  Line('C := Copy(A)');
  C := Copy(A, 5, 1);
  Line('C := Copy(A, 5, 1)');
  C := Copy(A, 0, 1);
  Line('C := Copy(A, 0, 1)');
  C := Copy(C, 0, 1);
  Line('C := Copy(C, 0, 1)');
  H := A;
  SetLength(A, 3);
  Line('shared SetLength(A, 3) of 3');
  WriteLn(Pointer(A) = Pointer(H));
  H := nil;
  Line('H released');
end;

procedure TryDelete(const Name: string; Index, Count: Integer);
var
  A, H: TInts;
begin
  A := [1, 2, 3];
  H := A;
  Delete(A, Index, Count);
  WriteLn(Name, ' same=', Pointer(A) = Pointer(H), ' len=', Length(A));
end;

procedure Integers;
var
  IA, IB, IC: TInts;
  P: Pointer;
begin
  IA := [1, 2, 3];
  P := Pointer(IA);
  IA := IA + IB + IB;
  WriteLn('unique IA := IA + E + E same=', Pointer(IA) = P);
  IA := IA + IB;
  WriteLn('unique IA := IA + E same=', Pointer(IA) = P);
  Delete(IA, 0, 0);
  WriteLn('unique Delete(IA, 0, 0) same=', Pointer(IA) = P);
  IB := IA;
  IA := IA + IC + IB;
  WriteLn('IA := IA + E + IB, IB holding IA same=', Pointer(IA) = Pointer(IB), ' ', Length(IA));
  IB := IA;
  Delete(IA, 0, 0);
  WriteLn('shared Delete(IA, 0, 0) same=', Pointer(IA) = Pointer(IB));
  IB := IA;
  Insert(Copy(IB, 0, 0), IA, 0);
  WriteLn('shared Insert(empty) same=', Pointer(IA) = Pointer(IB));
  TryDelete('Delete(A, 5, 1)', 5, 1);
  TryDelete('Delete(A, -1, 1)', -1, 1);
  TryDelete('Delete(A, 1, -1)', 1, -1);
  TryDelete('Delete(A, 0, 3)', 0, 3);
end;

begin
  Joins;
  Line('joins ended');
  Inserts;
  Line('inserts ended');
  Deletes;
  Line('deletes ended');
  Integers;
end.

(* Output:
setup: I1 I2 I3 I4 I5
nil C := A + B: A0=2a0 A0=3a1 I6 I7 A6=4b0 A7=5b1
[0a0 0a1 6b0 7b1 ]
unique C := A + B: F0a0 F0a1 F6b0 F7b1 A0=2a0 A0=3a1 I8 I9 A8=4b0 A9=5b1
shared C := A + B: A0=2a0 A0=3a1 I10 I11 A10=4b0 A11=5b1
old C released: F0a0 F0a1 F8b0 F9b1
unique A := A + B: I12 I13 A12=4b0 A13=5b1
[2a0 3a1 12b0 13b1 ]
shared A := A + B: A0=2a0 A0=3a1 A0=12b0 A0=13b1 I14 I15 A14=4b0 A15=5b1
[0a0 0a1 0b0 0b1 14b0 15b1 ][2a0 3a1 12b0 13b1 ]
H released: F2a0 F3a1 F12b0 F13b1
A made: F0a0 F0a1 F0b0 F0b1 F14b0 F15b1 I16 I17
A := B + A: I18 I19 I20 I21 A18=4b0 A19=5b1 A20=16a0 A21=17a1 F16a0 F17a1
[18b0 19b1 20a0 21a1 ]
A made: F18b0 F19b1 F20a0 F21a1 I22 I23
unique A := A + A: I24 I25 A24=22a0 A25=23a1
[22a0 23a1 24a0 25a1 ]
A made: F22a0 F23a1 F24a0 F25a1 I26 I27
shared A := A + A: A0=26a0 A0=27a1 I28 I29 A28=0a0 A29=0a1
[0a0 0a1 28a0 29a1 ][26a0 27a1 ]
H released: F26a0 F27a1
H := B: I30 F30h0
H := A + B, H holding B: I31 I32 I33 I34 I35 I36 A31=0a0 A32=0a1 A33=28a0 A34=29a1 A35=4b0 A36=5b1
C made: F0a0 F0a1 F10b0 F11b1 I37
C := B + B: F37c0 A0=4b0 A0=5b1 I38 I39 A38=0b0 A39=0b1
A, D made: F0a0 F0a1 F28a0 F29a1 I40 I41 I42
C := A + B + D: I43 I44 I45 I46 I47 A43=40a0 A44=41a1 A45=4b0 A46=5b1 A47=42d0 F0b0 F0b1 F38b0 F39b1
[43a0 44a1 45b0 46b1 47d0 ]
unique A := A + B + D: I48 I49 I50 A48=4b0 A49=5b1 A50=42d0
[40a0 41a1 48b0 49b1 50d0 ]
shared A := Concat(A, B, D): F31a0 F32a1 F33a0 F34a1 F35b0 F36b1 A0=40a0 A0=41a1 A0=48b0 A0=49b1 A0=50d0 I51 I52 I53 A51=4b0 A52=5b1 A53=42d0
H released: F40a0 F41a1 F48b0 F49b1 F50d0
A := A + D + A: I54 I55 I56 I57 I58 I59 I60 I61 I62 I63 I64 I65 I66 I67 I68 I69 I70 A54=0a0 A55=0a1 A56=0b0 A57=0b1 A58=0d0 A59=51b0 A60=52b1 A61=53d0 A62=42d0 A63=0a0 A64=0a1 A65=0b0 A66=0b1 A67=0d0 A68=51b0 A69=52b1 A70=53d0 F0a0 F0a1 F0b0 F0b1 F0d0 F51b0 F52b1 F53d0
A := B + A + D: I71 I72 I73 I74 I75 I76 I77 I78 I79 I80 I81 I82 I83 I84 I85 I86 I87 I88 I89 I90 A71=4b0 A72=5b1 A73=54a0 A74=55a1 A75=56b0 A76=57b1 A77=58d0 A78=59b0 A79=60b1 A80=61d0 A81=62d0 A82=63a0 A83=64a1 A84=65b0 A85=66b1 A86=67d0 A87=68b0 A88=69b1 A89=70d0 A90=42d0 F54a0 F55a1 F56b0 F57b1 F58d0 F59b0 F60b1 F61d0 F62d0 F63a0 F64a1 F65b0 F66b1 F67d0 F68b0 F69b1 F70d0
A made: F71b0 F72b1 F73a0 F74a1 F75b0 F76b1 F77d0 F78b0 F79b1 F80d0 F81d0 F82a0 F83a1 F84b0 F85b1 F86d0 F87b0 F88b1 F89d0 F90d0 I91 I92
C := A + E: F43a0 F44a1 F45b0 F46b1 F47d0
[91a0 92a1 ] TRUE
C := E + A:
[91a0 92a1 ] TRUE
C := Concat(A, B): A0=91a0 A0=92a1 I93 I94 A93=4b0 A94=5b1
A := A + [X]: I95 A95=1x I96 A96=95x F95x
[91a0 92a1 96x ]
A := [X] + A: I97 A97=1x I98 I99 I100 I101 A98=97x A99=91a0 A100=92a1 A101=96x F91a0 F92a1 F96x F97x
[98x 99a0 100a1 101x ]
Take(A + B): A0=98x A0=99a0 A0=100a1 A0=101x I102 I103 A102=4b0 A103=5b1 take6 F0x F0a0 F0a1 F0x F102b0 F103b1
Take(A + B + D): I104 I105 I106 I107 I108 I109 I110 A104=98x A105=99a0 A106=100a1 A107=101x A108=4b0 A109=5b1 A110=42d0 take7 F104x F105a0 F106a1 F107x F108b0 F109b1 F110d0
C, E, A nil: F0a0 F0a1 F93b0 F94b1 F98x F99a0 F100a1 F101x
nil A := A + B + B: I111 I112 I113 I114 A111=4b0 A112=5b1 A113=4b0 A114=5b1
[111b0 112b1 113b0 114b1 ]
joins ended: F1x F42d0 F4b0 F5b1 F111b0 F112b1 F113b0 F114b1
setup: I115 I116 I117 I118 I119 I120 I121
unique Insert(B, A, 1): I122 I123 A123=119a2 A122=118a1 A118=120b0 A119=121b1
[117a0 118b0 119b1 122a1 123a2 ]
A made: F117a0 F118b0 F119b1 F122a1 F123a2 I124 I125 I126
shared Insert(X, A, 1): A0=124a0 A0=125a1 A0=126a2 I127 A127=0a2 A0=0a1 A0=115x
[0a0 0x 0a1 127a2 ][124a0 125a1 126a2 ]
H released: F124a0 F125a1 F126a2
A made: F0a0 F0x F0a1 F127a2 I128 I129 I130
Insert([X, Y], A, 3): I131 I132 A131=115x A132=116y I133 I134 A133=131x A134=132y F131x F132y
[128a0 129a1 130a2 133x 134y ]
A made: F128a0 F129a1 F130a2 F133x F134y I135 I136
Insert(X, A, 7): I137 A137=115x
Insert(X, A, -2): I138 A138=137x A137=136a1 A136=135a0 A135=115x
[135x 136a0 137a1 138x ]
A nil: F135x F136a0 F137a1 F138x
nil Insert(X, A, 0): I139 A139=115x
A nil: F139x
nil Insert(B, A, 0): I140 I141 A140=120b0 A141=121b1
FALSE
A made: F140b0 F141b1 I142 I143
Insert(nil, A, 1):
Insert(A, A, 1): I144 I145 A145=143a1 A144=143a1 A143=142a0
[142a0 143a0 144a1 145a1 ]
A made: F142a0 F143a0 F144a1 F145a1 I146 I147
Insert(A, A, 0): I148 I149 A149=147a1 A148=146a0 A147=147a1 A146=146a0
[146a0 147a1 148a0 149a1 ]
A made: F146a0 F147a1 F148a0 F149a1 I150 I151
shared Insert(A, A, 2): A0=150a0 A0=151a1 I152 I153 A153=0a1 A152=0a0
[0a0 0a1 152a0 153a1 ][150a0 151a1 ]
H released: F150a0 F151a1
A made: F0a0 F0a1 F152a0 F153a1 I154 I155
Insert(B, A, 1), B holding A: F120b0 F121b1 A0=154a0 A0=155a1 I156 I157 A157=0a1 A156=0a1 A0=0a0
[0a0 0a0 156a1 157a1 ][154a0 155a1 ]
B nil: F154a0 F155a1
inserts ended: F116y F115x F0a0 F0a0 F156a1 F157a1
A made: I158 I159 I160 I161 I162
unique Delete(A, 1, 2): A159=161a3 A160=162a4 F161a3 F162a4
[158a0 159a3 160a4 ]
shared Delete(A, 0, 1): A0=158a0 A0=159a3 A0=160a4 A0=0a3 A0=0a4 F0a4
[0a3 0a4 ][158a0 159a3 160a4 ]
H released: F158a0 F159a3 F160a4
A made: F0a3 F0a4 I163 I164 I165 I166
Delete(A, 2, 9): F165a2 F166a3
Delete(A, 5, 1):
Delete(A, -1, 1):
Delete(A, 0, 0):
Delete(A, 0, 2): F163a0 F164a1
0 TRUE
A made: I167 I168 I169
shared Delete(A, 5, 1): A0=167a0 A0=168a1 A0=169a2
FALSE
H released: F167a0 F168a1 F169a2
C made: I170 I171
unique C := Copy(A, 1, 2): A0=0a1 A0=0a2 F170c0 F171c1
C := Copy(A): A0=0a0 A0=0a1 A0=0a2 F0a1 F0a2
C := Copy(A, 5, 1): F0a0 F0a1 F0a2
C := Copy(A, 0, 1): A0=0a0
C := Copy(C, 0, 1): A0=0a0 F0a0
shared SetLength(A, 3) of 3: A0=0a0 A0=0a1 A0=0a2
FALSE
H released: F0a0 F0a1 F0a2
deletes ended: F0a0 F0a0 F0a1 F0a2
unique IA := IA + E + E same=TRUE
unique IA := IA + E same=TRUE
unique Delete(IA, 0, 0) same=TRUE
IA := IA + E + IB, IB holding IA same=FALSE 6
shared Delete(IA, 0, 0) same=FALSE
shared Insert(empty) same=TRUE
Delete(A, 5, 1) same=FALSE len=3
Delete(A, -1, 1) same=FALSE len=3
Delete(A, 1, -1) same=FALSE len=3
Delete(A, 0, 3) same=FALSE len=0
*)
