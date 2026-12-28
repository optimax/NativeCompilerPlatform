program WideCharSetMessage;

{ W1050's message, the same whether the program uses System.SysUtils and System.Character or not, as dcc64 37.0 gives it
  (TO-DO-PAS "Native Pascal: W1050's Message as dcc64's"): it points to 'CharInSet' in 'System.SysUtils' and to
  'TCharHelper.IsInArray' in 'System.Character'; in a routine and in the program's statements. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Character;

function IsVowel(C: Char): Boolean;
begin
  Result := C in ['a', 'e', 'i', 'o', 'u'];
end;

var
  C: Char;
begin
  C := 'x';
  if C in ['x'..'z'] then
    WriteLn(IsVowel(C), CharInSet(C, ['a']), C.IsInArray(['a']));
end.
