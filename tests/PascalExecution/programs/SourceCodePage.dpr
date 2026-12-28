program SourceCodePage;
{ A source file without a byte-order mark whose bytes are no valid UTF-8 (TO-DO-PAS "Native Pascal: A Source File
  Without a Byte-Order Mark", the user's answer (c)) is read in Windows' ANSI code page, as dcc64 37.0 reads it: this
  program, its unit SourceCodePageUnit and its include file SourceCodePage.inc hold the bytes $E9, $FC, $F1 and $C8 of
  code page 1252 inside quotes, written as bytes, not as UTF-8; its output is dcc64's under code page 1252. }

{$APPTYPE CONSOLE}

uses
  SourceCodePageUnit;

{$I SourceCodePage.inc}

var
  S: string;
  C: Char;
  A: AnsiString;

begin
  S := 'ι';
  WriteLn(Ord(S[1]), ' ', Length(S));
  S := 'ιό';
  WriteLn(Ord(S[1]), ' ', Ord(S[2]), ' ', Length(S));
  C := 'ι';
  WriteLn(Ord(C));
  A := 'ι';
  WriteLn(Ord(A[1]), ' ', Length(A));
  WriteLn(Ord(UnitText[1]), ' ', Ord(UnitText[2]), ' ', Length(UnitText));
  WriteLn(Ord(IncludedText[1]), ' ', Length(IncludedText));
end.

(* Output:
233 1
233 252 2
233
233 1
241 120 2
200 2
*)
