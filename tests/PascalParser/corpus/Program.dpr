program Corpus(Input, Output);
{ The corpus of tests\PascalParser (TO-DO-PAS "Aster: The Parser"): a program's sections. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  Shapes in 'Shapes.pas',
  Generics.Collections;

label
  10, Done;

const
  Answer = 42;
  Greeting = 'Hello, ' + 'World!';
  Mask = $FF and not $0F;
  Ratio: Double = 1.5;
  Big = 1_000_000;
  Bits = %1010_1010;

resourcestring
  SError = 'Something failed: %s';

type
  TColor = (Red, Green = 5, Blue);
  TColors = set of TColor;
  TDigit = 0..9;
  TCallback = procedure(const Message: string) of object;

var
  Counter: Integer = 0;
  Names: array of string;
  Current: TColor;

threadvar
  Depth: Integer;

procedure Report(const Message: string); forward;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

procedure Report(const Message: string);
var
  Line: string;
begin
  Line := Format('[%d] %s', [Counter, Message]);
  WriteLn(Line);
  Inc(Counter);
end;

begin
  Report(Greeting);
  if Twice(Answer) > 80 then
    goto Done;
10:
  Report('never');
Done:
  Current := Blue;
  WriteLn(Ord(Current):4, Ratio:8:2);
end.
