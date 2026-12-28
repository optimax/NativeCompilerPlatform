// A program without its heading, and text after its end (TO-DO-PAS "Aster: The Parser"). Written for these checks.
uses
  System.SysUtils;

var
  I: Integer;

begin
  for I := 1 to 3 do
    WriteLn(I);
end.
Delphi reads nothing after the final end., so this text is no Pascal:
'an unterminated string, {$IFDEF X} a directive, (* an open comment, and } a stray brace.
