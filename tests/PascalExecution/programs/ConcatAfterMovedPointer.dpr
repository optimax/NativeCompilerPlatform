program ConcatAfterMovedPointer;
{ Concat's joins after a character pointer moved on by an integer and after the AnsiString a Variant beside a character
  pointer or an array of AnsiChar makes, as dcc64 37.0 types them (TO-DO-PAS "Native Pascal: Concat's Type After a Moved
  Pointer or a Variant's AnsiString, as dcc64"): the moved PAnsiChar or PChar, an array of characters from 0 moved too, is
  joined on as + joins one, a character constant into an AnsiString of its byte (one beyond the ANSI code page narrowed),
  a string constant into a string, an AnsiString, a short string, an AnsiChar or a Char into an AnsiString, a string or a
  UTF8String into a string, a WideString into a WideString; a PChar's into a string; the Variant's AnsiString joined on as
  an AnsiString variable is, a constant into an AnsiString, each in a routine, a unit's method and the main block, an
  overload of each string type taking the join. dcc64's output, the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants, ConcatAfterMovedPointerUnit;

{ The text where it is ASCII, its codes after it. }
procedure Codes(const Kind: string; const S: UnicodeString);
var
  I: Integer;
  Ascii: Boolean;
begin
  Ascii := True;
  for I := 1 to Length(S) do
    if Ord(S[I]) > 127 then Ascii := False;
  Write(Kind, ' ', Length(S));
  if Ascii then Write(' [', S, ']');
  for I := 1 to Length(S) do Write(' ', Ord(S[I]));
  WriteLn;
end;

procedure T(const S: ShortString); overload;
begin
  WriteLn('ShortString ', Length(S));
end;

procedure T(const S: AnsiString); overload;
var
  I: Integer;
begin
  Write('AnsiString ', Length(S), ' [');
  for I := 1 to Length(S) do
    if Ord(S[I]) < 128 then Write(S[I]) else Write('#', Ord(S[I]));
  WriteLn(']');
end;

procedure T(const S: UnicodeString); overload;
begin
  Codes('string', S);
end;

procedure T(const S: WideString); overload;
begin
  Codes('WideString', S);
end;

procedure T(const V: Variant); overload;
begin
  WriteLn('Variant [', V, ']');
end;

procedure T(P: PChar); overload;
begin
  WriteLn('PChar [', P, ']');
end;

procedure T(P: PAnsiChar); overload;
begin
  WriteLn('PAnsiChar [', P, ']');
end;

const
  KZ = 'z';
  KXY = 'xy';

procedure Moved(PA: PAnsiChar; PC: PChar; I: Integer);
var
  S: string;
  A: AnsiString;
  SS: ShortString;
  AC: AnsiChar;
  C: Char;
  WS: WideString;
  U8: UTF8String;
  R: RawByteString;
begin
  S := 'S'; A := 'A'; SS := 'SS'; AC := 'c'; C := 'C'; WS := 'W'; U8 := 'U'; R := 'R';
  T(Concat(PA, I, 'z'));
  T(Concat(PA, I, 'xy'));
  T(Concat(PA, 1, 'z'));
  T(Concat(PA, I, KZ));
  T(Concat(PA, I, KXY));
  T(Concat(PA, I, #$0101));
  T(Concat(PA, I, 'q'#$0101));
  T(Concat(PA, I, #$20AC));
  T(Concat(PA, I, #200));
  T(Concat(PA, I, S));
  T(Concat(PA, I, A));
  T(Concat(PA, I, SS));
  T(Concat(PA, I, AC));
  T(Concat(PA, I, C));
  T(Concat(PA, I, WS));
  T(Concat(PA, I, U8));
  T(Concat(PA, I, R));
  T(Concat(PA, I, 'z', 'w'));
  T(Concat(PA, I, 'z', S));
  T(Concat(PA, I, 'z', AC));
  T(Concat(PA, I, 'z', C));
  T(Concat(PA, I, #$0101, S));
  T(Concat(PA, I, SS, 'q'));
  T(Concat(I, PA, 'z'));
  T(Concat(PA, I, I, 'z'));
  T(Concat(PC, I, 'z'));
  T(Concat(PC, I, 'xy'));
  T(Concat(PC, I, A));
  T(Concat(PC, I, AC));
  T(Concat(I, PC, 'x'));
end;

procedure Arrays(I: Integer);
var
  AA0: array[0..3] of AnsiChar;
  CA0: array[0..3] of Char;
  A: AnsiString;
begin
  AA0[0] := 'k'; AA0[1] := 'l'; AA0[2] := 'm'; AA0[3] := #0;
  CA0[0] := 'n'; CA0[1] := 'o'; CA0[2] := 'p'; CA0[3] := #0;
  A := 'A';
  T(Concat(AA0, I, 'z'));
  T(Concat(AA0, I, 'xy'));
  T(Concat(AA0, I, #$0101));
  T(Concat(AA0, I, A));
  T(Concat(CA0, I, 'z'));
  T(Concat(CA0, I, A));
  T(Concat(I, AA0, 'z'));
  T(Concat(I, AA0, 'xy'));
end;

procedure Opened(const AA: array of AnsiChar; I: Integer);
begin
  T(Concat(AA, I, 'z'));
  T(Concat(AA, I, 'xy'));
end;

procedure Variants(const V: Variant; PA: PAnsiChar; PC: PChar);
var
  AA0: array[0..3] of AnsiChar;
  S: string;
  C: Char;
  WS: WideString;
  U8: UTF8String;
  R: RawByteString;
begin
  AA0[0] := 'k'; AA0[1] := 'l'; AA0[2] := 'm'; AA0[3] := #0;
  S := 'S'; C := 'C'; WS := 'W'; U8 := 'U'; R := 'R';
  T(Concat(V, PA, 'q'));
  T(Concat(V, PA, 'qr'));
  T(Concat(V, PA, #$0101));
  T(Concat(V, PA, 'q'#$0101));
  T(Concat(V, PA, KXY));
  T(Concat(V, AA0, 'q'));
  T(Concat(V, AA0, 'qr'));
  T(Concat(PA, V, 'q'));
  T(Concat(AA0, V, 'qr'));
  T(Concat(V, PC, 'q'));
  T(Concat(V, PA, S));
  T(Concat(V, PA, C));
  T(Concat(V, PA, WS));
  T(Concat(V, PA, U8));
  T(Concat(V, PA, R));
  T(Concat(V, PA, 'q', 'r'));
  T(Concat(V, PA, 'q', S));
  try
    T(Concat(V, PA, 'q', V));
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  T(Concat(PC, 2, V));
  T(Concat(PA, 1, V, 'z'));
end;

var
  PA: PAnsiChar;
  V: Variant;
  Joiner: TJoiner;
begin
  Moved('abcd', 'efgh', 1);
  Arrays(1);
  Opened(['a', 'b', 'c', #0], 1);
  Opened(['a', 'b', 'c'], 2);
  Variants('vv', 'abcd', 'efgh');
  Variants(7, 'ab', 'cd');
  PA := 'main';
  V := 'v';
  T(Concat(PA, 2, 'x'));
  T(Concat(PA, 2, 'xy'));
  T(Concat(V, PA, 'x'));
  T(Concat(V, PA, 'xy'));
  WriteLn(Concat(PA, 1, 'q') = 'ainq', ' ', Concat(V, PA, 'q') + 'r', ' ', VarType(Concat(V, PA, 'q', V)), ' ',
    VarType(Concat(PA, 1, V, V)));
  V := 5;
  T(Concat(V, 2, PChar('cd')));
  T(Concat(V, 2, PA, 'z'));
  Joiner := TJoiner.Create;
  Joiner.Tag := 't';
  Joiner.Join('unit', 2);
  WriteLn(TJoiner.Joined('pq', 1, 'v'));
  Joiner.Free;
end.
(* Output:
AnsiString 4 [bcdz]
string 5 [bcdxy] 98 99 100 120 121
AnsiString 4 [bcdz]
AnsiString 4 [bcdz]
string 5 [bcdxy] 98 99 100 120 121
AnsiString 4 [bcda]
string 5 98 99 100 113 257
AnsiString 4 [bcd#128]
AnsiString 4 [bcd#200]
string 4 [bcdS] 98 99 100 83
AnsiString 4 [bcdA]
AnsiString 5 [bcdSS]
AnsiString 4 [bcdc]
AnsiString 4 [bcdC]
WideString 4 [bcdW] 98 99 100 87
string 4 [bcdU] 98 99 100 85
AnsiString 4 [bcdR]
AnsiString 5 [bcdzw]
string 5 [bcdzS] 98 99 100 122 83
AnsiString 5 [bcdzc]
string 5 [bcdzC] 98 99 100 122 67
string 5 [bcdaS] 98 99 100 97 83
AnsiString 6 [bcdSSq]
AnsiString 4 [bcdz]
AnsiString 3 [cdz]
string 4 [fghz] 102 103 104 122
string 5 [fghxy] 102 103 104 120 121
string 4 [fghA] 102 103 104 65
string 4 [fghc] 102 103 104 99
string 4 [fghx] 102 103 104 120
AnsiString 3 [lmz]
string 4 [lmxy] 108 109 120 121
AnsiString 3 [lma]
AnsiString 3 [lmA]
string 3 [opz] 111 112 122
string 3 [opA] 111 112 65
AnsiString 3 [lmz]
string 4 [lmxy] 108 109 120 121
AnsiString 3 [bcz]
string 4 [bcxy] 98 99 120 121
AnsiString 2 [cz]
string 3 [cxy] 99 120 121
AnsiString 7 [vvabcdq]
AnsiString 8 [vvabcdqr]
AnsiString 7 [vvabcda]
AnsiString 8 [vvabcdqa]
AnsiString 8 [vvabcdxy]
AnsiString 6 [vvklmq]
AnsiString 7 [vvklmqr]
AnsiString 7 [abcdvvq]
AnsiString 7 [klmvvqr]
AnsiString 7 [vvefghq]
string 7 [vvabcdS] 118 118 97 98 99 100 83
string 7 [vvabcdC] 118 118 97 98 99 100 67
WideString 7 [vvabcdW] 118 118 97 98 99 100 87
string 7 [vvabcdU] 118 118 97 98 99 100 85
AnsiString 7 [vvabcdR]
AnsiString 8 [vvabcdqr]
string 8 [vvabcdqS] 118 118 97 98 99 100 113 83
Variant [vvabcdqvv]
AnsiString 4 [ghvv]
AnsiString 6 [bcdvvz]
AnsiString 4 [7abq]
AnsiString 5 [7abqr]
AnsiString 4 [7aba]
AnsiString 5 [7abqa]
AnsiString 5 [7abxy]
AnsiString 5 [7klmq]
AnsiString 6 [7klmqr]
AnsiString 4 [ab7q]
AnsiString 6 [klm7qr]
AnsiString 4 [7cdq]
string 4 [7abS] 55 97 98 83
string 4 [7abC] 55 97 98 67
WideString 4 [7abW] 55 97 98 87
string 4 [7abU] 55 97 98 85
AnsiString 4 [7abR]
AnsiString 5 [7abqr]
string 5 [7abqS] 55 97 98 113 83
EVariantTypeCastError: Could not convert variant of type (String) into type (Double)
AnsiString 1 [7]
AnsiString 3 [b7z]
AnsiString 3 [inx]
string 4 [inxy] 105 110 120 121
AnsiString 6 [vmainx]
AnsiString 7 [vmainxy]
TRUE vmainqr 256 256
AnsiString 3 [7cd]
AnsiString 6 [7mainz]
AnsiString 3 [itk]
string 4 [itkl]
AnsiString 3 [itt]
AnsiString 4 [itkt]
vpqwq!
*)
