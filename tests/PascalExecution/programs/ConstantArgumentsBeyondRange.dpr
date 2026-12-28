program ConstantArgumentsBeyondRange;

{ An integer constant beyond the range of its parameter's integer type (TO-DO-PAS "Native Pascal: W1012 for an Integer
  Constant Beyond Every Overload's Range"), as dcc64 37.0 compiles it: W1012, and the call made with the value cut to
  the parameter type's size and sign. Of overloads, one whose parameter holds the constant is chosen first, then any
  other the argument converts to, a Variant's too, and only then one that does not hold it: the largest type first, an
  unsigned one before a signed one of its size, a SmallInt before a Byte (Random(10000000000) calls Random(Integer),
  which has no Int64 overload). Parameters of each integer size, a subrange, negative constants, typed and untyped
  constants, constant expressions and typecasts, a method's, a class method's and a procedural value's call. A typed
  constant is a variable to the program and is converted with no warning; a typecast's constant is already of its
  type. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TSmall = 1..10;
  TWide = -1000..1000;
  TTake = procedure(A: Word);

  TCounter = class
    procedure Add(A: ShortInt); overload;
    procedure Add(A: SmallInt); overload;
    class procedure Show(A: Cardinal);
  end;

const
  K = 10000000000;
  TC: Int64 = 10000000000;

procedure TCounter.Add(A: ShortInt);
begin
  WriteLn('Add ShortInt ', A);
end;

procedure TCounter.Add(A: SmallInt);
begin
  WriteLn('Add SmallInt ', A);
end;

class procedure TCounter.Show(A: Cardinal);
begin
  WriteLn('Show ', A);
end;

procedure One(A: Integer); begin WriteLn('One ', A); end;
procedure I8(A: ShortInt); begin WriteLn('I8 ', A); end;
procedure U8(A: Byte); begin WriteLn('U8 ', A); end;
procedure I16(A: SmallInt); begin WriteLn('I16 ', A); end;
procedure U16(A: Word); begin WriteLn('U16 ', A); end;
procedure U32(A: Cardinal); begin WriteLn('U32 ', A); end;
procedure I64(A: Int64); begin WriteLn('I64 ', A); end;
procedure U64(A: UInt64); begin WriteLn('U64 ', A); end;
procedure Small(A: TSmall); begin WriteLn('Small ', A); end;
procedure Wide(A: TWide); begin WriteLn('Wide ', A); end;
procedure Two(A: Byte; B: Integer); begin WriteLn('Two ', A, ' ', B); end;
procedure ConstOne(const A: Integer); begin WriteLn('ConstOne ', A); end;

procedure B(X: Byte); overload; begin WriteLn('B Byte ', X); end;
procedure B(X: ShortInt); overload; begin WriteLn('B ShortInt ', X); end;

procedure C(X: Byte); overload; begin WriteLn('C Byte ', X); end;
procedure C(X: Word); overload; begin WriteLn('C Word ', X); end;

procedure D(X: Integer); overload; begin WriteLn('D Integer ', X); end;
procedure D(X: Cardinal); overload; begin WriteLn('D Cardinal ', X); end;

procedure E(X: Integer); overload; begin WriteLn('E Integer ', X); end;
procedure E(const X: string); overload; begin WriteLn('E string ', X); end;

procedure F(X: Byte); overload; begin WriteLn('F Byte ', X); end;
procedure F(X: Double); overload; begin WriteLn('F Double ', X:0:0); end;

procedure G(X: Byte); overload; begin WriteLn('G Byte ', X); end;
procedure G(X: Int64); overload; begin WriteLn('G Int64 ', X); end;

procedure H(X: ShortInt); overload; begin WriteLn('H ShortInt ', X); end;
procedure H(X: Word); overload; begin WriteLn('H Word ', X); end;

procedure L(X: Byte; Y: Integer); overload; begin WriteLn('L Byte ', X, ' ', Y); end;
procedure L(X: ShortInt; Y: Integer); overload; begin WriteLn('L ShortInt ', X, ' ', Y); end;

procedure M(X: Integer; const Y: Integer); overload; begin WriteLn('M Integer Integer ', X, ' ', Y); end;
procedure M(X: Byte; const Y: string); overload; begin WriteLn('M Byte string ', X, ' ', Y); end;

procedure N(X: Byte); overload; begin WriteLn('N Byte ', X); end;
procedure N(X: Char); overload; begin WriteLn('N Char ', Ord(X)); end;

procedure Q(X: Integer); overload; begin WriteLn('Q Integer ', X); end;
procedure Q(const X: Variant); overload; begin WriteLn('Q Variant ', X); end;

procedure R(X: Word); overload; begin WriteLn('R Word ', X); end;
procedure R(X: SmallInt); overload; begin WriteLn('R SmallInt ', X); end;

procedure S(X: Cardinal); overload; begin WriteLn('S Cardinal ', X); end;
procedure S(X: Word); overload; begin WriteLn('S Word ', X); end;

procedure U(X: Int64); overload; begin WriteLn('U Int64 ', X); end;
procedure U(X: Integer); overload; begin WriteLn('U Integer ', X); end;

var
  Take: TTake;
  Counter: TCounter;

begin
  RandSeed := 12345;
  WriteLn('Random ', Random(10000000000), ' ', RandSeed);
  WriteLn('Random ', Random(-10000000000), ' ', RandSeed);
  WriteLn('Random ', Random(K), ' ', RandSeed);
  One(10000000000);
  One(-10000000000);
  One(2147483648);
  I8(200);
  I8(-200);
  U8(256);
  U8(-1);
  I16(40000);
  U16(70000);
  U16(-1);
  U32(-1);
  U32(10000000000);
  I64(10000000000000000000);
  U64(-1);
  U64(-K);
  Small(20);
  Small(0);
  Small(300);
  Small(Byte(20));
  Wide(5000);
  Wide(70000);
  Two(300,
    K);
  ConstOne(K);
  One(K);
  One(TC);
  One(5000000000 * 2);
  One(High(Int64));
  One(Int64(10000000000));
  One(Integer(10000000000));
  One(-K);
  One(K div 3);
  B(300);
  B(-200);
  B(200);
  C(70000);
  C(-1);
  D(10000000000);
  D(-3000000000);
  D(3000000000);
  E(10000000000);
  F(300);
  G(300);
  H(-200);
  H(70000);
  L(300, 1);
  M(300, 'a');
  M(300, 1);
  N(300);
  Q(10000000000);
  R(-40000);
  R(70000);
  S(-1);
  S(10000000000);
  U(10000000000000000000);
  Counter := TCounter.Create;
  Counter.Add(40000);
  Counter.Add(-200);
  TCounter.Show(-5);
  Counter.Free;
  Take := U16;
  Take(70000);
end.

(* Output:
Random 543369455 1655067934
Random 834759109 1242767767
Random 112431618 342459380
One 1410065408
One -1410065408
One -2147483648
I8 -56
I8 56
U8 0
U8 255
I16 -25536
U16 4464
U16 65535
U32 4294967295
U32 1410065408
I64 -8446744073709551616
U64 18446744073709551615
U64 18446744063709551616
Small 20
Small 0
Small 44
Small 20
Wide 5000
Wide 4464
Two 44 1410065408
ConstOne 1410065408
One 1410065408
One 1410065408
One 1410065408
One -1
One 1410065408
One 1410065408
One -1410065408
One -961633963
B Byte 44
B Byte 56
B Byte 200
C Word 4464
C Word 65535
D Cardinal 1410065408
D Cardinal 1294967296
D Cardinal 3000000000
E Integer 1410065408
F Double 300
G Int64 300
H Word 65336
H Word 4464
L Byte 44 1
M Byte string 44 a
M Integer Integer 300 1
N Byte 44
Q Variant 10000000000
R Word 25536
R Word 4464
S Cardinal 4294967295
S Cardinal 1410065408
U Int64 -8446744073709551616
Add SmallInt -25536
Add SmallInt -200
Show 4294967291
U16 4464
*)
