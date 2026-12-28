program StringJoinTypes;

// The types + and Concat give two operands of strings, characters, arrays of AnsiChar, character pointers and
// constants, as dcc64 37.0 types them (TO-DO-PAS "Native Pascal: Byte String Joins Typed as dcc64 Types Them", "Native
// Pascal: The Types of RawByteString's and WideString's Joins", "Native Pascal: WideString Joins Typed WideString as dcc64
// Types Them", "Native Pascal: An Array of AnsiChar Joined as a Short String"): a WideString beside anything but UTF-16
// text that is no constant a WideString; UTF-16 text that is no constant (a string, a Char, a PChar) beside anything else
// a string; two byte strings the left's type where both are of one code page or either is a RawByteString, the variable's
// beside a constant, a string otherwise; a byte string beside a short string, a character or a constant its own type
// where it is a RawByteString or of the system's code page, a string otherwise; a short string, an AnsiChar or an array
// of AnsiChar beside another or a constant a short string (a string[N]; the test ShortJoinTypes), an AnsiString beyond
// 254 characters. Each pair's type by its TypeInfo, the pairs dcc64 or npas refuses, and Concat(A1, PC) and
// Concat(PC, A1), which npas types otherwise (the Language Reference's section 16, item 6), as '-'; then the overload of
// each string type some joins take. dcc64 37.0 prints the same.

{$APPTYPE CONSOLE}

uses System.TypInfo;

type
  TA1252 = type AnsiString(1252);
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
  TS20 = string[20];
  TAA = array[0..3] of AnsiChar;
  TA1 = array[1..3] of AnsiChar;
  TT = class
    class function N<T>(const X: T): string; static;
  end;

var
  S: string; W: WideString; A: AnsiString; A52: TA1252; A51: TA1251; U: UTF8String; R: RawByteString;
  SS: ShortString; S5: TS5; S20: TS20; C: Char; AC: AnsiChar; AA: TAA; A1: TA1; PC: PChar; PA: PAnsiChar;

class function TT.N<T>(const X: T): string;
var
  Name: string;
begin
  // The type's short name: s string, w WideString, a AnsiString, a52 TA1252, a51 TA1251, u UTF8String,
  // r RawByteString, ss a short string.
  Name := string(PTypeInfo(TypeInfo(T))^.Name);
  if PTypeInfo(TypeInfo(T))^.Kind = tkString then Result := 'ss'
  else if Name = 'string' then Result := 's'
  else if Name = 'WideString' then Result := 'w'
  else if Name = 'AnsiString' then Result := 'a'
  else if Name = 'TA1252' then Result := 'a52'
  else if Name = 'TA1251' then Result := 'a51'
  else if Name = 'UTF8String' then Result := 'u'
  else if Name = 'RawByteString' then Result := 'r'
  else Result := Name;
  while Length(Result) < 4 do Result := ' ' + Result;
end;

procedure O(const X: string); overload; begin WriteLn(' string') end;
procedure O(const X: WideString); overload; begin WriteLn(' WideString') end;
procedure O(const X: AnsiString); overload; begin WriteLn(' AnsiString') end;
procedure O(const X: TA1252); overload; begin WriteLn(' TA1252') end;
procedure O(const X: TA1251); overload; begin WriteLn(' TA1251') end;
procedure O(const X: UTF8String); overload; begin WriteLn(' UTF8String') end;
procedure O(const X: RawByteString); overload; begin WriteLn(' RawByteString') end;
procedure O(const X: ShortString); overload; begin WriteLn(' ShortString') end;

function GetSS: ShortString;
begin
  Result := 'g';
end;

begin
  S := 's'; W := 'w'; A := 'a'; A52 := 'b'; A51 := 'c'; U := 'u'; R := 'r'; SS := 'ss'; S5 := 's5'; S20 := 's20';
  C := 'c'; AC := 'd'; AA := 'aa'; A1 := 'a1x'; PC := 'pc'; PA := 'pa';
  WriteLn('+');
  WriteLn('        S    W    A  A52  A51    U    R   SS   S5    C   AC   AA   A1   PC   PA    x   xy  200');
  Write('S   ');
  Write(' ', TT.N(S + S));
  Write(' ', TT.N(S + W));
  Write(' ', TT.N(S + A));
  Write(' ', TT.N(S + A52));
  Write(' ', TT.N(S + A51));
  Write(' ', TT.N(S + U));
  Write(' ', TT.N(S + R));
  Write(' ', TT.N(S + SS));
  Write(' ', TT.N(S + S5));
  Write(' ', TT.N(S + C));
  Write(' ', TT.N(S + AC));
  Write(' ', TT.N(S + AA));
  Write(' ', TT.N(S + A1));
  Write(' ', TT.N(S + PC));
  Write(' ', TT.N(S + PA));
  Write(' ', TT.N(S + 'x'));
  Write(' ', TT.N(S + 'xy'));
  Write(' ', TT.N(S + #200));
  WriteLn;
  Write('W   ');
  Write(' ', TT.N(W + S));
  Write(' ', TT.N(W + W));
  Write(' ', TT.N(W + A));
  Write(' ', TT.N(W + A52));
  Write(' ', TT.N(W + A51));
  Write(' ', TT.N(W + U));
  Write(' ', TT.N(W + R));
  Write(' ', TT.N(W + SS));
  Write(' ', TT.N(W + S5));
  Write(' ', TT.N(W + C));
  Write(' ', TT.N(W + AC));
  Write(' ', TT.N(W + AA));
  Write(' ', TT.N(W + A1));
  Write(' ', TT.N(W + PC));
  Write(' ', TT.N(W + PA));
  Write(' ', TT.N(W + 'x'));
  Write(' ', TT.N(W + 'xy'));
  Write(' ', TT.N(W + #200));
  WriteLn;
  Write('A   ');
  Write(' ', TT.N(A + S));
  Write(' ', TT.N(A + W));
  Write(' ', TT.N(A + A));
  Write(' ', TT.N(A + A52));
  Write(' ', TT.N(A + A51));
  Write(' ', TT.N(A + U));
  Write(' ', TT.N(A + R));
  Write(' ', TT.N(A + SS));
  Write(' ', TT.N(A + S5));
  Write(' ', TT.N(A + C));
  Write(' ', TT.N(A + AC));
  Write(' ', TT.N(A + AA));
  Write(' ', TT.N(A + A1));
  Write(' ', TT.N(A + PC));
  Write(' ', TT.N(A + PA));
  Write(' ', TT.N(A + 'x'));
  Write(' ', TT.N(A + 'xy'));
  Write(' ', TT.N(A + #200));
  WriteLn;
  Write('A52 ');
  Write(' ', TT.N(A52 + S));
  Write(' ', TT.N(A52 + W));
  Write(' ', TT.N(A52 + A));
  Write(' ', TT.N(A52 + A52));
  Write(' ', TT.N(A52 + A51));
  Write(' ', TT.N(A52 + U));
  Write(' ', TT.N(A52 + R));
  Write(' ', TT.N(A52 + SS));
  Write(' ', TT.N(A52 + S5));
  Write(' ', TT.N(A52 + C));
  Write(' ', TT.N(A52 + AC));
  Write(' ', TT.N(A52 + AA));
  Write(' ', TT.N(A52 + A1));
  Write(' ', TT.N(A52 + PC));
  Write(' ', TT.N(A52 + PA));
  Write(' ', TT.N(A52 + 'x'));
  Write(' ', TT.N(A52 + 'xy'));
  Write(' ', TT.N(A52 + #200));
  WriteLn;
  Write('A51 ');
  Write(' ', TT.N(A51 + S));
  Write(' ', TT.N(A51 + W));
  Write(' ', TT.N(A51 + A));
  Write(' ', TT.N(A51 + A52));
  Write(' ', TT.N(A51 + A51));
  Write(' ', TT.N(A51 + U));
  Write(' ', TT.N(A51 + R));
  Write(' ', TT.N(A51 + SS));
  Write(' ', TT.N(A51 + S5));
  Write(' ', TT.N(A51 + C));
  Write(' ', TT.N(A51 + AC));
  Write(' ', TT.N(A51 + AA));
  Write(' ', TT.N(A51 + A1));
  Write(' ', TT.N(A51 + PC));
  Write(' ', TT.N(A51 + PA));
  Write(' ', TT.N(A51 + 'x'));
  Write(' ', TT.N(A51 + 'xy'));
  Write(' ', TT.N(A51 + #200));
  WriteLn;
  Write('U   ');
  Write(' ', TT.N(U + S));
  Write(' ', TT.N(U + W));
  Write(' ', TT.N(U + A));
  Write(' ', TT.N(U + A52));
  Write(' ', TT.N(U + A51));
  Write(' ', TT.N(U + U));
  Write(' ', TT.N(U + R));
  Write(' ', TT.N(U + SS));
  Write(' ', TT.N(U + S5));
  Write(' ', TT.N(U + C));
  Write(' ', TT.N(U + AC));
  Write(' ', TT.N(U + AA));
  Write(' ', TT.N(U + A1));
  Write(' ', TT.N(U + PC));
  Write(' ', TT.N(U + PA));
  Write(' ', TT.N(U + 'x'));
  Write(' ', TT.N(U + 'xy'));
  Write(' ', TT.N(U + #200));
  WriteLn;
  Write('R   ');
  Write(' ', TT.N(R + S));
  Write(' ', TT.N(R + W));
  Write(' ', TT.N(R + A));
  Write(' ', TT.N(R + A52));
  Write(' ', TT.N(R + A51));
  Write(' ', TT.N(R + U));
  Write(' ', TT.N(R + R));
  Write(' ', TT.N(R + SS));
  Write(' ', TT.N(R + S5));
  Write(' ', TT.N(R + C));
  Write(' ', TT.N(R + AC));
  Write(' ', TT.N(R + AA));
  Write(' ', TT.N(R + A1));
  Write(' ', TT.N(R + PC));
  Write(' ', TT.N(R + PA));
  Write(' ', TT.N(R + 'x'));
  Write(' ', TT.N(R + 'xy'));
  Write(' ', TT.N(R + #200));
  WriteLn;
  Write('SS  ');
  Write(' ', TT.N(SS + S));
  Write(' ', TT.N(SS + W));
  Write(' ', TT.N(SS + A));
  Write(' ', TT.N(SS + A52));
  Write(' ', TT.N(SS + A51));
  Write(' ', TT.N(SS + U));
  Write(' ', TT.N(SS + R));
  Write(' ', TT.N(SS + SS));
  Write(' ', TT.N(SS + S5));
  Write(' ', TT.N(SS + C));
  Write(' ', TT.N(SS + AC));
  Write(' ', TT.N(SS + AA));
  Write(' ', TT.N(SS + A1));
  Write(' ', TT.N(SS + PC));
  Write(' ', TT.N(SS + PA));
  Write(' ', TT.N(SS + 'x'));
  Write(' ', TT.N(SS + 'xy'));
  Write(' ', TT.N(SS + #200));
  WriteLn;
  Write('S5  ');
  Write(' ', TT.N(S5 + S));
  Write(' ', TT.N(S5 + W));
  Write(' ', TT.N(S5 + A));
  Write(' ', TT.N(S5 + A52));
  Write(' ', TT.N(S5 + A51));
  Write(' ', TT.N(S5 + U));
  Write(' ', TT.N(S5 + R));
  Write(' ', TT.N(S5 + SS));
  Write(' ', TT.N(S5 + S5));
  Write(' ', TT.N(S5 + C));
  Write(' ', TT.N(S5 + AC));
  Write(' ', TT.N(S5 + AA));
  Write(' ', TT.N(S5 + A1));
  Write(' ', TT.N(S5 + PC));
  Write(' ', TT.N(S5 + PA));
  Write(' ', TT.N(S5 + 'x'));
  Write(' ', TT.N(S5 + 'xy'));
  Write(' ', TT.N(S5 + #200));
  WriteLn;
  Write('C   ');
  Write(' ', TT.N(C + S));
  Write(' ', TT.N(C + W));
  Write(' ', TT.N(C + A));
  Write(' ', TT.N(C + A52));
  Write(' ', TT.N(C + A51));
  Write(' ', TT.N(C + U));
  Write(' ', TT.N(C + R));
  Write(' ', TT.N(C + SS));
  Write(' ', TT.N(C + S5));
  Write(' ', TT.N(C + C));
  Write(' ', TT.N(C + AC));
  Write(' ', TT.N(C + AA));
  Write(' ', TT.N(C + A1));
  Write(' ', TT.N(C + PC));
  Write(' ', TT.N(C + PA));
  Write(' ', TT.N(C + 'x'));
  Write(' ', TT.N(C + 'xy'));
  Write(' ', TT.N(C + #200));
  WriteLn;
  Write('AC  ');
  Write(' ', TT.N(AC + S));
  Write(' ', TT.N(AC + W));
  Write(' ', TT.N(AC + A));
  Write(' ', TT.N(AC + A52));
  Write(' ', TT.N(AC + A51));
  Write(' ', TT.N(AC + U));
  Write(' ', TT.N(AC + R));
  Write(' ', TT.N(AC + SS));
  Write(' ', TT.N(AC + S5));
  Write(' ', TT.N(AC + C));
  Write(' ', TT.N(AC + AC));
  Write(' ', TT.N(AC + AA));
  Write(' ', TT.N(AC + A1));
  Write(' ', TT.N(AC + PC));
  Write(' ', TT.N(AC + PA));
  Write(' ', TT.N(AC + 'x'));
  Write(' ', TT.N(AC + 'xy'));
  Write(' ', TT.N(AC + #200));
  WriteLn;
  Write('AA  ');
  Write(' ', TT.N(AA + S));
  Write(' ', TT.N(AA + W));
  Write(' ', TT.N(AA + A));
  Write(' ', TT.N(AA + A52));
  Write(' ', TT.N(AA + A51));
  Write(' ', TT.N(AA + U));
  Write(' ', TT.N(AA + R));
  Write(' ', TT.N(AA + SS));
  Write(' ', TT.N(AA + S5));
  Write(' ', TT.N(AA + C));
  Write(' ', TT.N(AA + AC));
  Write(' ', TT.N(AA + AA));
  Write(' ', TT.N(AA + A1));
  Write('    -');
  Write('    -');
  Write(' ', TT.N(AA + 'x'));
  Write(' ', TT.N(AA + 'xy'));
  Write(' ', TT.N(AA + #200));
  WriteLn;
  Write('A1  ');
  Write(' ', TT.N(A1 + S));
  Write(' ', TT.N(A1 + W));
  Write(' ', TT.N(A1 + A));
  Write(' ', TT.N(A1 + A52));
  Write(' ', TT.N(A1 + A51));
  Write(' ', TT.N(A1 + U));
  Write(' ', TT.N(A1 + R));
  Write(' ', TT.N(A1 + SS));
  Write(' ', TT.N(A1 + S5));
  Write(' ', TT.N(A1 + C));
  Write(' ', TT.N(A1 + AC));
  Write(' ', TT.N(A1 + AA));
  Write(' ', TT.N(A1 + A1));
  Write('    -');
  Write(' ', TT.N(A1 + PA));
  Write(' ', TT.N(A1 + 'x'));
  Write(' ', TT.N(A1 + 'xy'));
  Write(' ', TT.N(A1 + #200));
  WriteLn;
  Write('PC  ');
  Write(' ', TT.N(PC + S));
  Write(' ', TT.N(PC + W));
  Write(' ', TT.N(PC + A));
  Write(' ', TT.N(PC + A52));
  Write(' ', TT.N(PC + A51));
  Write(' ', TT.N(PC + U));
  Write(' ', TT.N(PC + R));
  Write(' ', TT.N(PC + SS));
  Write(' ', TT.N(PC + S5));
  Write(' ', TT.N(PC + C));
  Write(' ', TT.N(PC + AC));
  Write('    -');
  Write('    -');
  Write('    -');
  Write('    -');
  Write(' ', TT.N(PC + 'x'));
  Write(' ', TT.N(PC + 'xy'));
  Write(' ', TT.N(PC + #200));
  WriteLn;
  Write('PA  ');
  Write(' ', TT.N(PA + S));
  Write(' ', TT.N(PA + W));
  Write(' ', TT.N(PA + A));
  Write(' ', TT.N(PA + A52));
  Write(' ', TT.N(PA + A51));
  Write(' ', TT.N(PA + U));
  Write(' ', TT.N(PA + R));
  Write(' ', TT.N(PA + SS));
  Write(' ', TT.N(PA + S5));
  Write(' ', TT.N(PA + C));
  Write(' ', TT.N(PA + AC));
  Write('    -');
  Write(' ', TT.N(PA + A1));
  Write('    -');
  Write('    -');
  Write(' ', TT.N(PA + 'x'));
  Write(' ', TT.N(PA + 'xy'));
  Write(' ', TT.N(PA + #200));
  WriteLn;
  Write('x   ');
  Write(' ', TT.N('x' + S));
  Write(' ', TT.N('x' + W));
  Write(' ', TT.N('x' + A));
  Write(' ', TT.N('x' + A52));
  Write(' ', TT.N('x' + A51));
  Write(' ', TT.N('x' + U));
  Write(' ', TT.N('x' + R));
  Write(' ', TT.N('x' + SS));
  Write(' ', TT.N('x' + S5));
  Write(' ', TT.N('x' + C));
  Write(' ', TT.N('x' + AC));
  Write(' ', TT.N('x' + AA));
  Write(' ', TT.N('x' + A1));
  Write(' ', TT.N('x' + PC));
  Write(' ', TT.N('x' + PA));
  Write(' ', TT.N('x' + 'x'));
  Write(' ', TT.N('x' + 'xy'));
  Write(' ', TT.N('x' + #200));
  WriteLn;
  Write('xy  ');
  Write(' ', TT.N('xy' + S));
  Write(' ', TT.N('xy' + W));
  Write(' ', TT.N('xy' + A));
  Write(' ', TT.N('xy' + A52));
  Write(' ', TT.N('xy' + A51));
  Write(' ', TT.N('xy' + U));
  Write(' ', TT.N('xy' + R));
  Write(' ', TT.N('xy' + SS));
  Write(' ', TT.N('xy' + S5));
  Write(' ', TT.N('xy' + C));
  Write(' ', TT.N('xy' + AC));
  Write(' ', TT.N('xy' + AA));
  Write(' ', TT.N('xy' + A1));
  Write(' ', TT.N('xy' + PC));
  Write(' ', TT.N('xy' + PA));
  Write(' ', TT.N('xy' + 'x'));
  Write(' ', TT.N('xy' + 'xy'));
  Write(' ', TT.N('xy' + #200));
  WriteLn;
  Write('200 ');
  Write(' ', TT.N(#200 + S));
  Write(' ', TT.N(#200 + W));
  Write(' ', TT.N(#200 + A));
  Write(' ', TT.N(#200 + A52));
  Write(' ', TT.N(#200 + A51));
  Write(' ', TT.N(#200 + U));
  Write(' ', TT.N(#200 + R));
  Write(' ', TT.N(#200 + SS));
  Write(' ', TT.N(#200 + S5));
  Write(' ', TT.N(#200 + C));
  Write(' ', TT.N(#200 + AC));
  Write(' ', TT.N(#200 + AA));
  Write(' ', TT.N(#200 + A1));
  Write(' ', TT.N(#200 + PC));
  Write(' ', TT.N(#200 + PA));
  Write(' ', TT.N(#200 + 'x'));
  Write(' ', TT.N(#200 + 'xy'));
  Write(' ', TT.N(#200 + #200));
  WriteLn;
  WriteLn('Concat');
  WriteLn('        S    W    A  A52  A51    U    R   SS   S5    C   AC   AA   A1   PC   PA    x   xy  200');
  Write('S   ');
  Write(' ', TT.N(Concat(S, S)));
  Write(' ', TT.N(Concat(S, W)));
  Write(' ', TT.N(Concat(S, A)));
  Write(' ', TT.N(Concat(S, A52)));
  Write(' ', TT.N(Concat(S, A51)));
  Write(' ', TT.N(Concat(S, U)));
  Write(' ', TT.N(Concat(S, R)));
  Write(' ', TT.N(Concat(S, SS)));
  Write(' ', TT.N(Concat(S, S5)));
  Write(' ', TT.N(Concat(S, C)));
  Write(' ', TT.N(Concat(S, AC)));
  Write(' ', TT.N(Concat(S, AA)));
  Write(' ', TT.N(Concat(S, A1)));
  Write(' ', TT.N(Concat(S, PC)));
  Write(' ', TT.N(Concat(S, PA)));
  Write(' ', TT.N(Concat(S, 'x')));
  Write(' ', TT.N(Concat(S, 'xy')));
  Write(' ', TT.N(Concat(S, #200)));
  WriteLn;
  Write('W   ');
  Write(' ', TT.N(Concat(W, S)));
  Write(' ', TT.N(Concat(W, W)));
  Write(' ', TT.N(Concat(W, A)));
  Write(' ', TT.N(Concat(W, A52)));
  Write(' ', TT.N(Concat(W, A51)));
  Write(' ', TT.N(Concat(W, U)));
  Write(' ', TT.N(Concat(W, R)));
  Write(' ', TT.N(Concat(W, SS)));
  Write(' ', TT.N(Concat(W, S5)));
  Write(' ', TT.N(Concat(W, C)));
  Write(' ', TT.N(Concat(W, AC)));
  Write(' ', TT.N(Concat(W, AA)));
  Write(' ', TT.N(Concat(W, A1)));
  Write(' ', TT.N(Concat(W, PC)));
  Write(' ', TT.N(Concat(W, PA)));
  Write(' ', TT.N(Concat(W, 'x')));
  Write(' ', TT.N(Concat(W, 'xy')));
  Write(' ', TT.N(Concat(W, #200)));
  WriteLn;
  Write('A   ');
  Write(' ', TT.N(Concat(A, S)));
  Write(' ', TT.N(Concat(A, W)));
  Write(' ', TT.N(Concat(A, A)));
  Write(' ', TT.N(Concat(A, A52)));
  Write(' ', TT.N(Concat(A, A51)));
  Write(' ', TT.N(Concat(A, U)));
  Write(' ', TT.N(Concat(A, R)));
  Write(' ', TT.N(Concat(A, SS)));
  Write(' ', TT.N(Concat(A, S5)));
  Write(' ', TT.N(Concat(A, C)));
  Write(' ', TT.N(Concat(A, AC)));
  Write(' ', TT.N(Concat(A, AA)));
  Write(' ', TT.N(Concat(A, A1)));
  Write(' ', TT.N(Concat(A, PC)));
  Write(' ', TT.N(Concat(A, PA)));
  Write(' ', TT.N(Concat(A, 'x')));
  Write(' ', TT.N(Concat(A, 'xy')));
  Write(' ', TT.N(Concat(A, #200)));
  WriteLn;
  Write('A52 ');
  Write(' ', TT.N(Concat(A52, S)));
  Write(' ', TT.N(Concat(A52, W)));
  Write(' ', TT.N(Concat(A52, A)));
  Write(' ', TT.N(Concat(A52, A52)));
  Write(' ', TT.N(Concat(A52, A51)));
  Write(' ', TT.N(Concat(A52, U)));
  Write(' ', TT.N(Concat(A52, R)));
  Write(' ', TT.N(Concat(A52, SS)));
  Write(' ', TT.N(Concat(A52, S5)));
  Write(' ', TT.N(Concat(A52, C)));
  Write(' ', TT.N(Concat(A52, AC)));
  Write(' ', TT.N(Concat(A52, AA)));
  Write(' ', TT.N(Concat(A52, A1)));
  Write(' ', TT.N(Concat(A52, PC)));
  Write(' ', TT.N(Concat(A52, PA)));
  Write(' ', TT.N(Concat(A52, 'x')));
  Write(' ', TT.N(Concat(A52, 'xy')));
  Write(' ', TT.N(Concat(A52, #200)));
  WriteLn;
  Write('A51 ');
  Write(' ', TT.N(Concat(A51, S)));
  Write(' ', TT.N(Concat(A51, W)));
  Write(' ', TT.N(Concat(A51, A)));
  Write(' ', TT.N(Concat(A51, A52)));
  Write(' ', TT.N(Concat(A51, A51)));
  Write(' ', TT.N(Concat(A51, U)));
  Write(' ', TT.N(Concat(A51, R)));
  Write(' ', TT.N(Concat(A51, SS)));
  Write(' ', TT.N(Concat(A51, S5)));
  Write(' ', TT.N(Concat(A51, C)));
  Write(' ', TT.N(Concat(A51, AC)));
  Write(' ', TT.N(Concat(A51, AA)));
  Write(' ', TT.N(Concat(A51, A1)));
  Write(' ', TT.N(Concat(A51, PC)));
  Write(' ', TT.N(Concat(A51, PA)));
  Write(' ', TT.N(Concat(A51, 'x')));
  Write(' ', TT.N(Concat(A51, 'xy')));
  Write(' ', TT.N(Concat(A51, #200)));
  WriteLn;
  Write('U   ');
  Write(' ', TT.N(Concat(U, S)));
  Write(' ', TT.N(Concat(U, W)));
  Write(' ', TT.N(Concat(U, A)));
  Write(' ', TT.N(Concat(U, A52)));
  Write(' ', TT.N(Concat(U, A51)));
  Write(' ', TT.N(Concat(U, U)));
  Write(' ', TT.N(Concat(U, R)));
  Write(' ', TT.N(Concat(U, SS)));
  Write(' ', TT.N(Concat(U, S5)));
  Write(' ', TT.N(Concat(U, C)));
  Write(' ', TT.N(Concat(U, AC)));
  Write(' ', TT.N(Concat(U, AA)));
  Write(' ', TT.N(Concat(U, A1)));
  Write(' ', TT.N(Concat(U, PC)));
  Write(' ', TT.N(Concat(U, PA)));
  Write(' ', TT.N(Concat(U, 'x')));
  Write(' ', TT.N(Concat(U, 'xy')));
  Write(' ', TT.N(Concat(U, #200)));
  WriteLn;
  Write('R   ');
  Write(' ', TT.N(Concat(R, S)));
  Write(' ', TT.N(Concat(R, W)));
  Write(' ', TT.N(Concat(R, A)));
  Write(' ', TT.N(Concat(R, A52)));
  Write(' ', TT.N(Concat(R, A51)));
  Write(' ', TT.N(Concat(R, U)));
  Write(' ', TT.N(Concat(R, R)));
  Write(' ', TT.N(Concat(R, SS)));
  Write(' ', TT.N(Concat(R, S5)));
  Write(' ', TT.N(Concat(R, C)));
  Write(' ', TT.N(Concat(R, AC)));
  Write(' ', TT.N(Concat(R, AA)));
  Write(' ', TT.N(Concat(R, A1)));
  Write(' ', TT.N(Concat(R, PC)));
  Write(' ', TT.N(Concat(R, PA)));
  Write(' ', TT.N(Concat(R, 'x')));
  Write(' ', TT.N(Concat(R, 'xy')));
  Write(' ', TT.N(Concat(R, #200)));
  WriteLn;
  Write('SS  ');
  Write(' ', TT.N(Concat(SS, S)));
  Write(' ', TT.N(Concat(SS, W)));
  Write(' ', TT.N(Concat(SS, A)));
  Write(' ', TT.N(Concat(SS, A52)));
  Write(' ', TT.N(Concat(SS, A51)));
  Write(' ', TT.N(Concat(SS, U)));
  Write(' ', TT.N(Concat(SS, R)));
  Write(' ', TT.N(Concat(SS, SS)));
  Write(' ', TT.N(Concat(SS, S5)));
  Write(' ', TT.N(Concat(SS, C)));
  Write(' ', TT.N(Concat(SS, AC)));
  Write(' ', TT.N(Concat(SS, AA)));
  Write(' ', TT.N(Concat(SS, A1)));
  Write(' ', TT.N(Concat(SS, PC)));
  Write(' ', TT.N(Concat(SS, PA)));
  Write(' ', TT.N(Concat(SS, 'x')));
  Write(' ', TT.N(Concat(SS, 'xy')));
  Write(' ', TT.N(Concat(SS, #200)));
  WriteLn;
  Write('S5  ');
  Write(' ', TT.N(Concat(S5, S)));
  Write(' ', TT.N(Concat(S5, W)));
  Write(' ', TT.N(Concat(S5, A)));
  Write(' ', TT.N(Concat(S5, A52)));
  Write(' ', TT.N(Concat(S5, A51)));
  Write(' ', TT.N(Concat(S5, U)));
  Write(' ', TT.N(Concat(S5, R)));
  Write(' ', TT.N(Concat(S5, SS)));
  Write(' ', TT.N(Concat(S5, S5)));
  Write(' ', TT.N(Concat(S5, C)));
  Write(' ', TT.N(Concat(S5, AC)));
  Write(' ', TT.N(Concat(S5, AA)));
  Write(' ', TT.N(Concat(S5, A1)));
  Write(' ', TT.N(Concat(S5, PC)));
  Write(' ', TT.N(Concat(S5, PA)));
  Write(' ', TT.N(Concat(S5, 'x')));
  Write(' ', TT.N(Concat(S5, 'xy')));
  Write(' ', TT.N(Concat(S5, #200)));
  WriteLn;
  Write('C   ');
  Write(' ', TT.N(Concat(C, S)));
  Write(' ', TT.N(Concat(C, W)));
  Write(' ', TT.N(Concat(C, A)));
  Write(' ', TT.N(Concat(C, A52)));
  Write(' ', TT.N(Concat(C, A51)));
  Write(' ', TT.N(Concat(C, U)));
  Write(' ', TT.N(Concat(C, R)));
  Write(' ', TT.N(Concat(C, SS)));
  Write(' ', TT.N(Concat(C, S5)));
  Write(' ', TT.N(Concat(C, C)));
  Write(' ', TT.N(Concat(C, AC)));
  Write(' ', TT.N(Concat(C, AA)));
  Write(' ', TT.N(Concat(C, A1)));
  Write(' ', TT.N(Concat(C, PC)));
  Write(' ', TT.N(Concat(C, PA)));
  Write(' ', TT.N(Concat(C, 'x')));
  Write(' ', TT.N(Concat(C, 'xy')));
  Write(' ', TT.N(Concat(C, #200)));
  WriteLn;
  Write('AC  ');
  Write(' ', TT.N(Concat(AC, S)));
  Write(' ', TT.N(Concat(AC, W)));
  Write(' ', TT.N(Concat(AC, A)));
  Write(' ', TT.N(Concat(AC, A52)));
  Write(' ', TT.N(Concat(AC, A51)));
  Write(' ', TT.N(Concat(AC, U)));
  Write(' ', TT.N(Concat(AC, R)));
  Write(' ', TT.N(Concat(AC, SS)));
  Write(' ', TT.N(Concat(AC, S5)));
  Write(' ', TT.N(Concat(AC, C)));
  Write(' ', TT.N(Concat(AC, AC)));
  Write(' ', TT.N(Concat(AC, AA)));
  Write(' ', TT.N(Concat(AC, A1)));
  Write(' ', TT.N(Concat(AC, PC)));
  Write(' ', TT.N(Concat(AC, PA)));
  Write(' ', TT.N(Concat(AC, 'x')));
  Write(' ', TT.N(Concat(AC, 'xy')));
  Write(' ', TT.N(Concat(AC, #200)));
  WriteLn;
  Write('AA  ');
  Write(' ', TT.N(Concat(AA, S)));
  Write(' ', TT.N(Concat(AA, W)));
  Write(' ', TT.N(Concat(AA, A)));
  Write(' ', TT.N(Concat(AA, A52)));
  Write(' ', TT.N(Concat(AA, A51)));
  Write(' ', TT.N(Concat(AA, U)));
  Write(' ', TT.N(Concat(AA, R)));
  Write(' ', TT.N(Concat(AA, SS)));
  Write(' ', TT.N(Concat(AA, S5)));
  Write(' ', TT.N(Concat(AA, C)));
  Write(' ', TT.N(Concat(AA, AC)));
  Write(' ', TT.N(Concat(AA, AA)));
  Write(' ', TT.N(Concat(AA, A1)));
  Write('    -');
  Write('    -');
  Write(' ', TT.N(Concat(AA, 'x')));
  Write(' ', TT.N(Concat(AA, 'xy')));
  Write(' ', TT.N(Concat(AA, #200)));
  WriteLn;
  Write('A1  ');
  Write(' ', TT.N(Concat(A1, S)));
  Write(' ', TT.N(Concat(A1, W)));
  Write(' ', TT.N(Concat(A1, A)));
  Write(' ', TT.N(Concat(A1, A52)));
  Write(' ', TT.N(Concat(A1, A51)));
  Write(' ', TT.N(Concat(A1, U)));
  Write(' ', TT.N(Concat(A1, R)));
  Write(' ', TT.N(Concat(A1, SS)));
  Write(' ', TT.N(Concat(A1, S5)));
  Write(' ', TT.N(Concat(A1, C)));
  Write(' ', TT.N(Concat(A1, AC)));
  Write(' ', TT.N(Concat(A1, AA)));
  Write(' ', TT.N(Concat(A1, A1)));
  Write('    -');
  Write(' ', TT.N(Concat(A1, PA)));
  Write(' ', TT.N(Concat(A1, 'x')));
  Write(' ', TT.N(Concat(A1, 'xy')));
  Write(' ', TT.N(Concat(A1, #200)));
  WriteLn;
  Write('PC  ');
  Write(' ', TT.N(Concat(PC, S)));
  Write(' ', TT.N(Concat(PC, W)));
  Write(' ', TT.N(Concat(PC, A)));
  Write(' ', TT.N(Concat(PC, A52)));
  Write(' ', TT.N(Concat(PC, A51)));
  Write(' ', TT.N(Concat(PC, U)));
  Write(' ', TT.N(Concat(PC, R)));
  Write(' ', TT.N(Concat(PC, SS)));
  Write(' ', TT.N(Concat(PC, S5)));
  Write(' ', TT.N(Concat(PC, C)));
  Write(' ', TT.N(Concat(PC, AC)));
  Write('    -');
  Write('    -');
  Write('    -');
  Write('    -');
  Write(' ', TT.N(Concat(PC, 'x')));
  Write(' ', TT.N(Concat(PC, 'xy')));
  Write(' ', TT.N(Concat(PC, #200)));
  WriteLn;
  Write('PA  ');
  Write(' ', TT.N(Concat(PA, S)));
  Write(' ', TT.N(Concat(PA, W)));
  Write(' ', TT.N(Concat(PA, A)));
  Write(' ', TT.N(Concat(PA, A52)));
  Write(' ', TT.N(Concat(PA, A51)));
  Write(' ', TT.N(Concat(PA, U)));
  Write(' ', TT.N(Concat(PA, R)));
  Write(' ', TT.N(Concat(PA, SS)));
  Write(' ', TT.N(Concat(PA, S5)));
  Write(' ', TT.N(Concat(PA, C)));
  Write(' ', TT.N(Concat(PA, AC)));
  Write('    -');
  Write(' ', TT.N(Concat(PA, A1)));
  Write('    -');
  Write('    -');
  Write(' ', TT.N(Concat(PA, 'x')));
  Write(' ', TT.N(Concat(PA, 'xy')));
  Write(' ', TT.N(Concat(PA, #200)));
  WriteLn;
  Write('x   ');
  Write(' ', TT.N(Concat('x', S)));
  Write(' ', TT.N(Concat('x', W)));
  Write(' ', TT.N(Concat('x', A)));
  Write(' ', TT.N(Concat('x', A52)));
  Write(' ', TT.N(Concat('x', A51)));
  Write(' ', TT.N(Concat('x', U)));
  Write(' ', TT.N(Concat('x', R)));
  Write(' ', TT.N(Concat('x', SS)));
  Write(' ', TT.N(Concat('x', S5)));
  Write(' ', TT.N(Concat('x', C)));
  Write(' ', TT.N(Concat('x', AC)));
  Write(' ', TT.N(Concat('x', AA)));
  Write(' ', TT.N(Concat('x', A1)));
  Write(' ', TT.N(Concat('x', PC)));
  Write(' ', TT.N(Concat('x', PA)));
  Write(' ', TT.N(Concat('x', 'x')));
  Write(' ', TT.N(Concat('x', 'xy')));
  Write(' ', TT.N(Concat('x', #200)));
  WriteLn;
  Write('xy  ');
  Write(' ', TT.N(Concat('xy', S)));
  Write(' ', TT.N(Concat('xy', W)));
  Write(' ', TT.N(Concat('xy', A)));
  Write(' ', TT.N(Concat('xy', A52)));
  Write(' ', TT.N(Concat('xy', A51)));
  Write(' ', TT.N(Concat('xy', U)));
  Write(' ', TT.N(Concat('xy', R)));
  Write(' ', TT.N(Concat('xy', SS)));
  Write(' ', TT.N(Concat('xy', S5)));
  Write(' ', TT.N(Concat('xy', C)));
  Write(' ', TT.N(Concat('xy', AC)));
  Write(' ', TT.N(Concat('xy', AA)));
  Write(' ', TT.N(Concat('xy', A1)));
  Write(' ', TT.N(Concat('xy', PC)));
  Write(' ', TT.N(Concat('xy', PA)));
  Write(' ', TT.N(Concat('xy', 'x')));
  Write(' ', TT.N(Concat('xy', 'xy')));
  Write(' ', TT.N(Concat('xy', #200)));
  WriteLn;
  Write('200 ');
  Write(' ', TT.N(Concat(#200, S)));
  Write(' ', TT.N(Concat(#200, W)));
  Write(' ', TT.N(Concat(#200, A)));
  Write(' ', TT.N(Concat(#200, A52)));
  Write(' ', TT.N(Concat(#200, A51)));
  Write(' ', TT.N(Concat(#200, U)));
  Write(' ', TT.N(Concat(#200, R)));
  Write(' ', TT.N(Concat(#200, SS)));
  Write(' ', TT.N(Concat(#200, S5)));
  Write(' ', TT.N(Concat(#200, C)));
  Write(' ', TT.N(Concat(#200, AC)));
  Write(' ', TT.N(Concat(#200, AA)));
  Write(' ', TT.N(Concat(#200, A1)));
  Write(' ', TT.N(Concat(#200, PC)));
  Write(' ', TT.N(Concat(#200, PA)));
  Write(' ', TT.N(Concat(#200, 'x')));
  Write(' ', TT.N(Concat(#200, 'xy')));
  Write(' ', TT.N(Concat(#200, #200)));
  WriteLn;
  WriteLn('Overloads');
  Write('U + SS'); O(U + SS);
  Write('A + A52'); O(A + A52);
  Write('Concat(A, ''x'')'); O(Concat(A, 'x'));
  Write('SS + R'); O(SS + R);
  Write('R + SS'); O(R + SS);
  Write('A51 + SS'); O(A51 + SS);
  Write('A51 + A51'); O(A51 + A51);
  Write('A52 + A52'); O(A52 + A52);
  Write('U + U'); O(U + U);
  Write('R + A'); O(R + A);
  Write('A + R'); O(A + R);
  Write('R + R'); O(R + R);
  Write('R + ''x'''); O(R + 'x');
  Write('''x'' + R'); O('x' + R);
  Write('R + U'); O(R + U);
  Write('U + R'); O(U + R);
  Write('R + A51'); O(R + A51);
  Write('A51 + R'); O(A51 + R);
  Write('Concat(R, A)'); O(Concat(R, A));
  Write('W + A'); O(W + A);
  Write('A + W'); O(A + W);
  Write('W + ''x'''); O(W + 'x');
  Write('W + SS'); O(W + SS);
  Write('SS + W'); O(SS + W);
  Write('W + C'); O(W + C);
  Write('C + W'); O(C + W);
  Write('W + S'); O(W + S);
  Write('S + W'); O(S + W);
  Write('W + W'); O(W + W);
  Write('W + R'); O(W + R);
  Write('R + W'); O(R + W);
  Write('W + AA'); O(W + AA);
  Write('W + PA'); O(W + PA);
  Write('Concat(W, A)'); O(Concat(W, A));
  Write('Concat(A, W)'); O(Concat(A, W));
  Write('Concat(W, A, U)'); O(Concat(W, A, U));
  Write('Concat(A, U, W)'); O(Concat(A, U, W));
  Write('AA + ''x'''); O(AA + 'x');
  Write('AA + AC'); O(AA + AC);
  Write('AA + AA'); O(AA + AA);
  Write('S5 + AA'); O(S5 + AA);
  Write('SS + AA'); O(SS + AA);
  Write('AA + C'); O(AA + C);
  Write('S5 + ''x'''); O(S5 + 'x');
  Write('AC + AC'); O(AC + AC);
  Write('SS + ''x'''); O(SS + 'x');
  Write('SS + SS'); O(SS + SS);
  Write('ShortString(A1) + ''x'''); O(ShortString(A1) + 'x');
  Write('GetSS + ''x'''); O(GetSS + 'x');
  Write('A1 + PA'); O(A1 + PA);
  Write('PA + A1'); O(PA + A1);
  Write('S5 + S5'); O(S5 + S5);
  Write('S20 + ''a'''); O(S20 + 'a');
  Write('A + SS + U'); O(A + SS + U);
  Write('Concat(AA, ''x'', AC)'); O(Concat(AA, 'x', AC));
  Write('Concat(S5, S5, S5)'); O(Concat(S5, S5, S5));
end.

(* Output:
+
        S    W    A  A52  A51    U    R   SS   S5    C   AC   AA   A1   PC   PA    x   xy  200
S       s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s
W       s    w    w    w    w    w    w    w    w    s    w    w    w    s    w    w    w    w
A       s    w    a    a    s    s    a    a    a    s    a    a    a    s    a    a    a    a
A52     s    w  a52  a52    s    s  a52  a52  a52    s  a52  a52  a52    s  a52  a52  a52  a52
A51     s    w    s    s  a51    s  a51    s    s    s    s    s    s    s    s  a51  a51  a51
U       s    w    s    s    s    u    u    s    s    s    s    s    s    s    s    u    u    u
R       s    w    r    r    r    r    r    r    r    s    r    r    r    s    r    r    r    r
SS      s    w    a    a    s    s    a    a    a    s    a    a    a    s    a    a    a    a
S5      s    w    a    a    s    s    a    a   ss    s   ss   ss   ss    s    a   ss   ss   ss
C       s    s    s    s    s    s    s    s    s    s    s    a    a    s    a    s    s    s
AC      s    w    a    a    s    s    a    a   ss    s   ss   ss   ss    s    a    s    s   ss
AA      s    w    a    a    s    s    a    a   ss    a   ss   ss   ss    -    -   ss    s   ss
A1      s    w    a    a    s    s    a    a   ss    a   ss   ss   ss    -    a   ss    s   ss
PC      s    s    s    s    s    s    s    s    s    s    s    -    -    -    -    s    s    s
PA      s    w    a    a    s    s    a    a    a    a    a    -    a    -    -    a    s    a
x       s    w    a  a52  a51    u    r    a   ss    s    s   ss   ss    s    a    s    s    s
xy      s    w    a  a52  a51    u    r    a   ss    s    s    s    s    s    s    s    s    s
200     s    w    a  a52  a51    u    r    a   ss    s   ss   ss   ss    s    a    s    s    a
Concat
        S    W    A  A52  A51    U    R   SS   S5    C   AC   AA   A1   PC   PA    x   xy  200
S       s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s    s
W       s    w    w    w    w    w    w    w    w    s    w    w    w    s    w    w    w    w
A       s    w    a    a    s    s    a    a    a    s    a    a    a    s    a    a    a    a
A52     s    w  a52  a52    s    s  a52  a52  a52    s  a52  a52  a52    s  a52  a52  a52  a52
A51     s    w    s    s  a51    s  a51    s    s    s    s    s    s    s    s  a51  a51  a51
U       s    w    s    s    s    u    u    s    s    s    s    s    s    s    s    u    u    u
R       s    w    r    r    r    r    r    r    r    s    r    r    r    s    r    r    r    r
SS      s    w    a    a    s    s    a    a    a    s    a    a    a    s    a    a    a    a
S5      s    w    a    a    s    s    a    a   ss    s   ss   ss   ss    s    a   ss   ss   ss
C       s    s    s    s    s    s    s    s    s    s    s    a    a    s    a    s    s    s
AC      s    w    a    a    s    s    a    a   ss    s   ss   ss   ss    s    a    s    s   ss
AA      s    w    a    a    s    s    a    a   ss    a   ss   ss   ss    -    -   ss    s   ss
A1      s    w    a    a    s    s    a    a   ss    a   ss   ss   ss    -    a   ss    s   ss
PC      s    s    s    s    s    s    s    s    s    s    s    -    -    -    -    s    s    s
PA      s    w    a    a    s    s    a    a    a    a    a    -    a    -    -    a    s    a
x       s    w    a  a52  a51    u    r    a   ss    s    s   ss   ss    s    a    s    s    s
xy      s    w    a  a52  a51    u    r    a   ss    s    s    s    s    s    s    s    s    s
200     s    w    a  a52  a51    u    r    a   ss    s   ss   ss   ss    s    a    s    s    a
Overloads
U + SS string
A + A52 AnsiString
Concat(A, 'x') AnsiString
SS + R AnsiString
R + SS RawByteString
A51 + SS string
A51 + A51 TA1251
A52 + A52 TA1252
U + U UTF8String
R + A RawByteString
A + R AnsiString
R + R RawByteString
R + 'x' RawByteString
'x' + R RawByteString
R + U RawByteString
U + R UTF8String
R + A51 RawByteString
A51 + R TA1251
Concat(R, A) RawByteString
W + A WideString
A + W WideString
W + 'x' WideString
W + SS WideString
SS + W WideString
W + C string
C + W string
W + S string
S + W string
W + W WideString
W + R WideString
R + W WideString
W + AA WideString
W + PA WideString
Concat(W, A) WideString
Concat(A, W) WideString
Concat(W, A, U) WideString
Concat(A, U, W) string
AA + 'x' ShortString
AA + AC ShortString
AA + AA ShortString
S5 + AA ShortString
SS + AA AnsiString
AA + C AnsiString
S5 + 'x' ShortString
AC + AC ShortString
SS + 'x' AnsiString
SS + SS AnsiString
ShortString(A1) + 'x' AnsiString
GetSS + 'x' AnsiString
A1 + PA AnsiString
PA + A1 AnsiString
S5 + S5 ShortString
S20 + 'a' ShortString
A + SS + U string
Concat(AA, 'x', AC) ShortString
Concat(S5, S5, S5) ShortString
*)
