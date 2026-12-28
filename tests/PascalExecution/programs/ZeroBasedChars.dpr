program ZeroBasedChars;
{ Zero-based arrays of characters as null-terminated strings, Delphi's extended syntax (X+, its default; TO-DO-PAS
  "Native Pascal: Zero-Based Character Arrays as Null-Terminated Strings"): such an array given where a PChar or a
  PAnsiChar is expected is its first element's address; assigned or converted to a string, and written, it is its
  characters up to its first #0, or all of them where it has none; and SysUtils' and System.AnsiStrings' overloads are
  chosen by its element type. }
uses
  System.SysUtils, System.AnsiStrings;

type
  TName = array[0..7] of Char;

var
  Buffer: array[0..15] of Char;
  Bytes: array[0..15] of AnsiChar;
  Full: array[0..2] of Char;
  Name: TName;
  P: PChar;
  A: PAnsiChar;
  S: string;
  T: AnsiString;

procedure Show(Text: PChar);
begin
  WriteLn('PChar: ', Text);
end;

procedure ShowAnsi(Text: PAnsiChar);
begin
  WriteLn('PAnsiChar: ', Text);
end;

function Upper(const Text: string): string;
begin
  Result := UpperCase(Text);
end;

procedure Fill(var Target: TName);
begin
  StrPCopy(Target, 'named');
end;

begin
  StrCopy(Buffer, 'Hello');
  P := Buffer;
  WriteLn(P, ' ', StrLen(Buffer));
  S := Buffer;
  WriteLn(S, ' ', Length(S));
  WriteLn(string(Buffer), ' ', Upper(Buffer));
  WriteLn(Buffer);
  WriteLn('[', Buffer:8, ']');
  Show(Buffer);
  StrCat(Buffer, ', World');
  WriteLn(Buffer, ' ', StrLen(Buffer), ' ', StrComp(Buffer, 'Hello, World') = 0);
  P := Buffer;
  Inc(P, 7);
  WriteLn(P);

  System.AnsiStrings.StrCopy(Bytes, 'Bytes');
  A := Bytes;
  WriteLn(A, ' ', System.AnsiStrings.StrLen(Bytes));
  T := Bytes;
  WriteLn(T, ' ', Length(T));
  WriteLn(AnsiString(Bytes));
  WriteLn(Bytes);
  ShowAnsi(Bytes);

  Full[0] := 'a';
  Full[1] := 'b';
  Full[2] := 'c';
  S := Full;
  WriteLn(S, ' ', Length(S));
  WriteLn(Full);
  WriteLn(string(Full));

  Fill(Name);
  WriteLn(Name, ' ', StrLen(Name));
  S := Name;
  WriteLn('x' + S + 'y');

  WriteLn(StrLen(Buffer), ' ', System.AnsiStrings.StrLen(Bytes), ' ', StrLen(Name));
end.
(* Output:
Hello 5
Hello 5
Hello HELLO
Hello
[   Hello]
PChar: Hello
Hello, World 12 TRUE
World
Bytes 5
Bytes 5
Bytes
Bytes
PAnsiChar: Bytes
abc 3
abc
abc
named 5
xnamedy
12 5 5
*)
