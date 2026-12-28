program GenericConstantInference;
{ A type parameter inferred from an integer constant or nil given to it itself, as dcc64 37.0 infers it (TO-DO-PAS "Native
  Pascal: A Type Parameter Inferred From an Integer Constant or nil"): an integer constant that is no typecast's by its
  value (0..127 of one byte, Byte, 0..32767 of two, Word, 0..2147483647 of four, Cardinal, Int64; below 0 ShortInt,
  SmallInt, Integer, Int64), an untyped constant declared as one, an operation's, not's and Ord's by their values, SizeOf's
  0..2147483647, parenthesized and declared as a constant too, and in a bracketed list too; a typecast's, a typed
  constant's, High's and MaxInt by their types; nil an untyped Pointer, one instance with a Pointer variable's; to a value
  and a const parameter alike; two constants of one type one, nil twice a Pointer. Each line: the type's size, its kind
  (Ord of GetTypeKind), an integer's bounds, the argument's bytes; for a type of a name, the instance's class name and its
  count. dcc64's subranges' names (:3) are not npas's (the Language Reference's section 16, item 34), so they are not
  shown; the class variables the three subranges' instances share are GenericConstantRangeInstances'. }

{$APPTYPE CONSOLE}

uses
  System.TypInfo;

type
  TBox<T> = class
    class var Count: Integer;
  end;

  TRec = record
    A, B, C: Byte;
  end;

  TUtil = class
    class procedure Size<T>(X: T);
    class procedure SizeC<T>(const X: T);
    class procedure Named<T>(X: T);
    class procedure Two<T>(X, Y: T);
    class procedure Pair<T, U>(X: T; Y: U);
    class procedure Elem<T>(const A: array of T);
  end;

const
  K = 5;
  K300 = 300;
  KNeg = -1;
  KSum = 2 + 3;
  KS = SizeOf(TRec);
  TK: Integer = 5;
  TB: Byte = 7;

var
  I: Integer;
  B: Byte;
  N: Integer;
  P: Pointer;

procedure Bytes(Q: PByte; Size: Integer);
var
  J: Integer;
begin
  Write(':');
  for J := 0 to Size - 1 do
  begin
    if J > 0 then Write(',');
    Write(Q[J]);
  end;
end;

procedure Describe(Size: Integer; Kind: TTypeKind; Info: PTypeInfo);
begin
  Write(' ', Size, '/', Ord(Kind));
  if Kind = tkInteger then Write('[', GetTypeData(Info).MinValue, '..', GetTypeData(Info).MaxValue, ']');
end;

class procedure TUtil.Size<T>(X: T);
begin
  Describe(SizeOf(T), GetTypeKind(T), TypeInfo(T));
  Bytes(@X, SizeOf(T));
end;

class procedure TUtil.SizeC<T>(const X: T);
begin
  Describe(SizeOf(T), GetTypeKind(T), TypeInfo(T));
  Bytes(@X, SizeOf(T));
end;

class procedure TUtil.Named<T>(X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', SizeOf(T), ' ', TBox<T>.ClassName, '#', TBox<T>.Count);
end;

class procedure TUtil.Two<T>(X, Y: T);
begin
  Describe(SizeOf(T), GetTypeKind(T), TypeInfo(T));
  Bytes(@X, SizeOf(T));
  Bytes(@Y, SizeOf(T));
end;

class procedure TUtil.Pair<T, U>(X: T; Y: U);
begin
  Describe(SizeOf(T), GetTypeKind(T), TypeInfo(T));
  Describe(SizeOf(U), GetTypeKind(U), TypeInfo(U));
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
  Describe(SizeOf(T), GetTypeKind(T), TypeInfo(T));
  Bytes(@A[0], Length(A) * SizeOf(T));
end;

begin
  I := 3;
  B := 4;
  P := nil;
  Write('values:');
  TUtil.Size(5);
  TUtil.Size(127);
  TUtil.Size(128);
  TUtil.Size(255);
  TUtil.Size(256);
  TUtil.Size(300);
  TUtil.Size(32767);
  TUtil.Size(32768);
  TUtil.Size(65535);
  TUtil.Size(65536);
  TUtil.Size(2147483647);
  TUtil.Size(2147483648);
  TUtil.Size(4294967295);
  TUtil.Size(4294967296);
  TUtil.Size(5000000000);
  WriteLn;
  Write('signed:');
  TUtil.Size(-1);
  TUtil.Size(-128);
  TUtil.Size(-129);
  TUtil.Size(-32768);
  TUtil.Size(-32769);
  TUtil.Size(-2147483648);
  TUtil.Size(-2147483649);
  TUtil.Size(-5000000000);
  WriteLn;
  Write('constants:');
  TUtil.Size(K);
  TUtil.Size(K300);
  TUtil.Size(KNeg);
  TUtil.Size(KSum);
  TUtil.Size(2 + 3);
  TUtil.Size(5 * 100);
  TUtil.Size(Ord(300));
  TUtil.Size($FF);
  TUtil.Size(not 5);
  WriteLn;
  Write('sizes:');
  TUtil.Size(SizeOf(TRec));
  TUtil.Size((SizeOf(TRec)));
  TUtil.Size(KS);
  TUtil.Size(SizeOf(TRec) * 2);
  TUtil.Size(SizeOf(Int64));
  TUtil.Elem([SizeOf(TRec), SizeOf(Byte)]);
  WriteLn;
  Write('typed:');
  TUtil.Size(Byte(5));
  TUtil.Size(Integer(5));
  TUtil.Size(TK);
  TUtil.Size(TB);
  TUtil.Size(High(Integer));
  TUtil.Size(MaxInt);
  TUtil.Size(High(Byte));
  TUtil.Size(Low(Integer));
  WriteLn;
  Write('const:');
  TUtil.SizeC(5);
  TUtil.SizeC(300);
  TUtil.SizeC(-1);
  TUtil.SizeC(nil);
  WriteLn;
  Write('nil:');
  TUtil.Size(nil);
  WriteLn;
  Write('two:');
  TUtil.Two(5, 6);
  TUtil.Two(300, 400);
  TUtil.Two(nil, nil);
  TUtil.Pair(5, nil);
  TUtil.Pair(-1, 70000);
  WriteLn;
  Write('others:');
  TUtil.Size(1.5);
  TUtil.Size('a');
  TUtil.Size(True);
  WriteLn;
  Write('named:');
  TUtil.Named(200);
  TUtil.Named(Byte(9));
  TUtil.Named(B);
  TUtil.Named(40000);
  TUtil.Named(3000000000);
  TUtil.Named(5000000000);
  TUtil.Named(-5);
  TUtil.Named(ShortInt(-6));
  TUtil.Named(-300);
  TUtil.Named(-70000);
  TUtil.Named(I);
  TUtil.Named(Integer(5));
  TUtil.Named(MaxInt);
  TUtil.Named(High(Integer));
  TUtil.Named(TK);
  TUtil.Named(nil);
  TUtil.Named(nil);
  TUtil.Named(P);
  for N := 1 to 2 do TUtil.Named(250);
  WriteLn;
end.

(* Output:
values: 1/1[0..127]:5 1/1[0..127]:127 1/1[0..255]:128 1/1[0..255]:255 2/1[0..32767]:0,1 2/1[0..32767]:44,1 2/1[0..32767]:255,127 2/1[0..65535]:0,128 2/1[0..65535]:255,255 4/1[0..2147483647]:0,0,1,0 4/1[0..2147483647]:255,255,255,127 4/1[0..-1]:0,0,0,128 4/1[0..-1]:255,255,255,255 8/16:0,0,0,0,1,0,0,0 8/16:0,242,5,42,1,0,0,0
signed: 1/1[-128..127]:255 1/1[-128..127]:128 2/1[-32768..32767]:127,255 2/1[-32768..32767]:0,128 4/1[-2147483648..2147483647]:255,127,255,255 4/1[-2147483648..2147483647]:0,0,0,128 8/16:255,255,255,127,255,255,255,255 8/16:0,14,250,213,254,255,255,255
constants: 1/1[0..127]:5 2/1[0..32767]:44,1 1/1[-128..127]:255 1/1[0..127]:5 1/1[0..127]:5 2/1[0..32767]:244,1 2/1[0..32767]:44,1 1/1[0..255]:255 1/1[-128..127]:250
sizes: 4/1[0..2147483647]:3,0,0,0 4/1[0..2147483647]:3,0,0,0 4/1[0..2147483647]:3,0,0,0 1/1[0..127]:6 4/1[0..2147483647]:8,0,0,0 4/1[0..2147483647]:3,0,0,0,1,0,0,0
typed: 1/1[0..255]:5 4/1[-2147483648..2147483647]:5,0,0,0 4/1[-2147483648..2147483647]:5,0,0,0 1/1[0..255]:7 4/1[-2147483648..2147483647]:255,255,255,127 4/1[-2147483648..2147483647]:255,255,255,127 1/1[0..255]:255 4/1[-2147483648..2147483647]:0,0,0,128
const: 1/1[0..127]:5 2/1[0..32767]:44,1 1/1[-128..127]:255 8/20:0,0,0,0,0,0,0,0
nil: 8/20:0,0,0,0,0,0,0,0
two: 1/1[0..127]:5:6 2/1[0..32767]:44,1:144,1 8/20:0,0,0,0,0,0,0,0:0,0,0,0,0,0,0,0 1/1[0..127] 8/20 1/1[-128..127] 4/1[0..2147483647]
others: 8/4:0,0,0,0,0,0,248,63 2/9:97,0 1/3:1
named: 1 TBox<System.Byte>#1 1 TBox<System.Byte>#2 1 TBox<System.Byte>#3 2 TBox<System.Word>#1 4 TBox<System.Cardinal>#1 8 TBox<System.Int64>#1 1 TBox<System.ShortInt>#1 1 TBox<System.ShortInt>#2 2 TBox<System.SmallInt>#1 4 TBox<System.Integer>#1 4 TBox<System.Integer>#2 4 TBox<System.Integer>#3 4 TBox<System.Integer>#4 4 TBox<System.Integer>#5 4 TBox<System.Integer>#6 8 TBox<System.Pointer>#1 8 TBox<System.Pointer>#2 8 TBox<System.Pointer>#3 1 TBox<System.Byte>#4 1 TBox<System.Byte>#5
*)
