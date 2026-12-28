unit Included;
{ npas's command lines of .nlib files with include files (TO-DO-PAS "Native Pascal: Include Files in a Unit's .nlib"): its
  conditional defines come from IncludedDefines.inc and its interface's declarations from inc\IncludedDecls.inc, which
  takes more from IncludedMore.inc beside it; Included.nlib keeps their texts, so that UsesIncluded, copied alone into a
  folder without them, binds the interface as written, Shout among it only where INCLUDED_LOUD is defined. }

{$I IncludedDefines.inc}

interface

{$I inc\IncludedDecls.inc}

{$IFDEF INCLUDED_LOUD}
function Shout(const S: string): string;
{$ENDIF}

implementation

uses
  System.SysUtils;

function Describe(const P: TIncludedPoint): string;
begin
  Result := Format('(%d, %d)', [P.X, P.Y]);
end;

function Scaled(const P: TIncludedPoint; Factor: Integer): TIncludedPoint;
begin
  Result.X := P.X * Factor;
  Result.Y := P.Y * Factor;
end;

{$IFDEF INCLUDED_LOUD}
function Shout(const S: string): string;
begin
  Result := UpperCase(S) + '!';
end;
{$ENDIF}

end.
