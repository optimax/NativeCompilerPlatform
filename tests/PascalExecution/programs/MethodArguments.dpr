program MethodArguments;
{ Routines given to overloaded routines' procedural parameters (TO-DO-PAS "Native Pascal: Methods as Arguments of
  Overloaded Routines"): a method, a class method, a static class method, a standalone routine and an anonymous method,
  each taken as the routine itself by the overload whose parameter takes it, where another overload takes a string, an
  integer or a procedural type of the other kind (a method pointer or a plain routine); a method of one overload's
  object chosen by its type; and a function that needs no arguments, called where the overload takes its result. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TConvert = function(const S: string): string of object;
  TPlainConvert = function(const S: string): string;
  TMaker = reference to function(const S: string): string;

  TConverter = class
    Count: Integer;
    function Upper(const S: string): string;
    class function Twice(const S: string): string;
    class function Stars(const S: string): string; static;
    function Total: Integer;
  end;

function TConverter.Upper(const S: string): string;
begin
  Inc(Count);
  Result := UpperCase(S);
end;

class function TConverter.Twice(const S: string): string;
begin
  Result := S + S;
end;

class function TConverter.Stars(const S: string): string;
begin
  Result := '*' + S + '*';
end;

function TConverter.Total: Integer;
begin
  Result := Count * 10;
end;

function Reversed(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := Length(S) downto 1 do
    Result := Result + S[I];
end;

function Apply(const S, Prefix: string): string; overload;
begin
  Result := 'string ' + Prefix + S;
end;

function Apply(const S: string; Convert: TConvert): string; overload;
begin
  Result := 'method ' + Convert(S);
end;

function Apply(const S: string; Convert: TPlainConvert): string; overload;
begin
  Result := 'plain ' + Convert(S);
end;

function Make(const S: string; Maker: TMaker): string; overload;
begin
  Result := 'reference ' + Maker(S);
end;

function Make(const S: string; Count: Integer): string; overload;
begin
  Result := 'count ' + IntToStr(Count) + ' ' + S;
end;

procedure Report(const Text: string; Convert: TConvert); overload;
begin
  WriteLn(Text, ': ', Convert('m'));
end;

procedure Report(const Text: string; Value: Integer); overload;
begin
  WriteLn(Text, ': ', Value);
end;

var
  C: TConverter;
  Upper: TConvert;

begin
  C := TConverter.Create;
  WriteLn(Apply('abc', C.Upper));
  WriteLn(Apply('abc', 'x'));
  WriteLn(Apply('abc', Reversed));
  WriteLn(Apply('abc', C.Twice));
  WriteLn(Apply('abc', TConverter.Twice));
  WriteLn(Apply('abc', TConverter.Stars));
  Upper := C.Upper;
  WriteLn(Apply('def', Upper));
  WriteLn(Make('ghi', C.Upper));
  WriteLn(Make('ghi', Reversed));
  WriteLn(Make('ghi', function(const S: string): string begin Result := S + '!' end));
  WriteLn(Make('ghi', 3));
  Report('upper', C.Upper);
  Report('total', C.Total);
  WriteLn(C.Count);
  C.Free;
end.

(* Output:
method ABC
string xabc
plain cba
method abcabc
method abcabc
plain *abc*
method DEF
reference GHI
reference ihg
reference ghi!
count 3 ghi
upper: M
total: 40
4
*)
