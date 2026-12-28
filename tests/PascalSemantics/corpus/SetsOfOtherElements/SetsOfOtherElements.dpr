program SetsOfOtherElements;

{ A set given to a set type of elements it does not take, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2008 for a
  Set of Characters Given to a Set of Byte"): E2008 where both are named 'Set', a bracketed list's and an anonymous set
  type's (S := ['a'], S := CS, a typed constant's and an initialized variable's value), of constants or of variables
  (S := [C]); E2010 naming them where one has a name of its own ('TByteSet' and 'Set', 'TByteSet' and 'TCharSet'). }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;

const
  KC = ['a', 'b'];
  TKB: set of Byte = ['a'];

procedure TakeBytes(S: TByteSet);
begin
end;

var
  S: set of Byte;
  CS: set of AnsiChar;
  ES: set of TColor;
  NS: TByteSet;
  NCS: TCharSet;
  C: AnsiChar;
  I: Integer;
  S2: set of Byte = ['a'];
begin
  C := 'a'; I := 1;
  S := ['a'];
  S := KC;
  S := CS;
  CS := [1];
  ES := [1];
  S := [Red];
  ES := CS;
  S := [C];
  CS := [I];
  S := ['a'..'c'];
  CS := [Red];
  NS := ['a'];
  NS := [C];
  NS := NCS;
  NCS := NS;
  TakeBytes(['a']);
  TakeBytes(NCS);
  S := NS;
  NS := S;
  S := [1, I];
  CS := ['a', C];
  Writeln(SizeOf(TKB), SizeOf(S2));
end.
