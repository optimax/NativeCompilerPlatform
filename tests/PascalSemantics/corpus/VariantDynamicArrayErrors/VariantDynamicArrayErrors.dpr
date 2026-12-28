program VariantDynamicArrayErrors;

{ A variant given to a dynamic array without a typecast, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: A Variant Given
  to a Dynamic Array Without a Typecast"): taken by a dynamic array's const parameter, not by an open array (E2010) nor a
  var parameter (E2033); among overloads of a dynamic array and an Integer, a string or another dynamic array E2251. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TDyn = array of Integer;
  TBytes2 = array of Byte;

procedure Take(const D: TDyn);
begin
end;

procedure Open(const A: array of Integer);
begin
end;

procedure VarDyn(var D: TDyn);
begin
end;

procedure Over(const D: TDyn); overload;
begin
end;

procedure Over(I: Integer); overload;
begin
end;

procedure Over2(const D: TDyn); overload;
begin
end;

procedure Over2(const S: string); overload;
begin
end;

procedure Over3(const D: TDyn); overload;
begin
end;

procedure Over3(const D: TBytes2); overload;
begin
end;

var
  V: Variant;
begin
  V := VarArrayOf([1, 2]);
  Take(V);
  Open(V);
  VarDyn(V);
  Over(V);
  Over2(V);
  Over3(V);
end.
