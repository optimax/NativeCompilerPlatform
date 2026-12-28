program StrLenOfAnsiChars;
{ System.SysUtils' StrLen of a PAnsiChar, deprecated as dcc64 37.0 declares it (W1000 'Moved to the AnsiStrings unit' at
  each call), its count of bytes up to the first #0, of an array of AnsiChar too, and the PChar one for a PChar and a
  string constant; and a constant given to overloads of PAnsiChar and PChar as dcc64 37.0 chooses: an AnsiChar constant,
  #128 to #255 written so or a constant of one, the PAnsiChar's, any other string or character constant the PChar's
  (TO-DO-PAS "Native Pascal: W1058 Before Concat's E2010 With a Variant, and SysUtils' StrLen of a PAnsiChar"; Binder.Calls.cs'
  ArgumentCost). Written for these checks; dcc64 37.0's output. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

const
  C = 'const';
  CC = 'q';
  E = #$E9;

function F(const P: PAnsiChar): Integer; overload;
begin
  Result := 1;
end;

function F(const P: PChar): Integer; overload;
begin
  Result := 2;
end;

var
  PA: PAnsiChar;
  PW: PChar;
  A: AnsiString;
  N: Cardinal;
  Buf: array[0..9] of AnsiChar;
begin
  A := 'hello';
  PA := PAnsiChar(A);
  N := StrLen(PA);
  WriteLn(N);
  WriteLn(StrLen(PAnsiChar('')));
  Buf[0] := 'a';
  Buf[1] := 'b';
  Buf[2] := #0;
  WriteLn(StrLen(Buf));
  WriteLn(StrLen(PAnsiChar(@Buf[1])));
  PW := 'wide';
  WriteLn(StrLen(PW));
  WriteLn(StrLen('lit'));
  WriteLn(F('lit'), F('x'), F(#$E9), F(''), F(#0), F(#$0101), F(C), F(CC), F('a' + 'b'));
  WriteLn(F(#$41), F(#$7F), F(#$80), F(#$81), F(#$FF), F(#$100), F('a'#$E9), F(#$E9'a'), F(#$E9#$E9), F(E),
    F(Chr($E9)), F(#233));
end.

(* Output:
5
0
2
1
4
3
221222222
221112222121
*)
