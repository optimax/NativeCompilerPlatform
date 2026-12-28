unit PointerDistancesUnit;
{ A unit's routine of PointerDistances (TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It"). }

interface

function UnitDistances: string;

implementation

uses
  System.SysUtils;

function UnitDistances: string;
var
  A0: array[0..7] of AnsiChar;
  P: Pointer;
  PC: PChar;
begin
  A0 := 'unit';
  P := @A0[3];
  PC := PChar(@A0[1]);
  Result := string((A0 + 1)^) + ' ' + IntToStr(P - A0) + ' ' + IntToStr(A0 - PC) + ' ' + IntToStr(PC - A0);
end;

end.
