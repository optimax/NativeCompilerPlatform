program SourceUtf8NoMark;
{ A source file without a byte-order mark whose bytes are all valid UTF-8 (TO-DO-PAS "Native Pascal: A Source File
  Without a Byte-Order Mark", the user's answer (c)) is read as UTF-8: this program, its unit SourceUtf8NoMarkUnit and
  its include file SourceUtf8NoMark.inc hold U+00C8, U+00E9 and U+20AC inside quotes as UTF-8, without a mark; a file
  with a mark (SourceUtf8Marked.inc, UTF-8, holding U+00C8) as its mark says. dcc64 37.0 reads the files without a
  mark in the ANSI code page, so that its program writes 2 195 710, 2 195 and 3 226 for the first three lines (the
  Language Reference's section 6, point 8); the last is dcc64's too. }

{$APPTYPE CONSOLE}

uses
  SourceUtf8NoMarkUnit;

{$I SourceUtf8NoMark.inc}
{$I SourceUtf8Marked.inc}

var
  S: string;

begin
  S := 'È';
  Write(Length(S));
  if Length(S) > 1 then Write(' ', Ord(S[1]), ' ', Ord(S[2])) else Write(' ', Ord(S[1]));
  WriteLn;
  WriteLn(Length(Utf8UnitText), ' ', Ord(Utf8UnitText[1]));
  WriteLn(Length(Utf8IncludedText), ' ', Ord(Utf8IncludedText[1]));
  WriteLn(Length(MarkedText), ' ', Ord(MarkedText[1]));
end.

(* Output:
1 200
1 233
1 8364
1 200
*)
