unit IncludedGeneric;
{ A unit with generics whose interface takes its declarations from an include file (TO-DO-PAS "Native Pascal: Include
  Files in a Unit's .nlib"): its view keeps its whole text (UnitLibrary.GenericView) and IncludedGeneric.nlib the include
  file's, so that UsesIncluded instantiates its generics without the file. }

interface

{$I IncludedGenericDecls.inc}

implementation

function Pick<T>(const A, B: T; Second: Boolean): T;
begin
  if Second then
    Result := B
  else
    Result := A;
end;

function Count: Integer;
begin
  Result := 2;
end;

end.
