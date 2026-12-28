unit LongStringsOffUnit;

{ The unit of LongStringsOff.dpr: string under $H-, and under LONGSTRINGS OFF after $H+, the long string as dcc64 37.0
  takes it. }

{$H-}

interface

function UnitLength: Integer;
function UnitSize: Integer;
function LongOffLength: Integer;
function LongOffSize: Integer;

implementation

function UnitLength: Integer;
var
  S: string;
  I: Integer;
begin
  S := '';
  for I := 1 to 300 do
    S := S + 'u';
  Result := Length(S);
end;

function UnitSize: Integer;
var
  S: string;
begin
  S := 'a';
  Result := SizeOf(S);
end;

{$H+}
{$LONGSTRINGS OFF}

function LongOffLength: Integer;
var
  S: string;
  I: Integer;
begin
  S := '';
  for I := 1 to 300 do
    S := S + 'l';
  Result := Length(S);
end;

function LongOffSize: Integer;
var
  S: string;
begin
  S := 'a';
  Result := SizeOf(S);
end;

end.
