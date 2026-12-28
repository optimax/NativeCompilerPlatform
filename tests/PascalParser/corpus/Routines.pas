unit Corpus.Routines;
{ Routines: directives, forward and external declarations, nested routines, overloads, open arrays, untyped parameters
  and attributes (TO-DO-PAS "Aster: The Parser"). Written for these checks. }

interface

type
  TCompareFunc = function(A, B: Integer): Integer;

function Sum(const Values: array of Integer): Integer; overload;
function Sum(A, B: Integer): Integer; overload; inline;
procedure Log(const Fmt: string; const Args: array of const);
procedure Untyped(var Buffer; const Data; out Size: Integer);
function Compare(A, B: Integer): Integer; deprecated 'Use CompareValue';
procedure Sort(var Items: array of Integer; Compare: TCompareFunc = nil);
[Unsafe] procedure Fill(const [Ref] Value: Integer; Count: NativeInt);
function Tick: Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount';
procedure Quit(Code: Cardinal); stdcall; noreturn; external 'kernel32.dll' name 'ExitProcess';

implementation

uses
  System.SysUtils;

procedure Helper; forward;

function Sum(const Values: array of Integer): Integer;
var
  V: Integer;
begin
  Result := 0;
  for V in Values do
    Inc(Result, V);
end;

function Sum(A, B: Integer): Integer;
begin
  Result := A + B;
end;

procedure Log(const Fmt: string; const Args: array of const);

  function Stamp: string;
  begin
    Result := FormatDateTime('hh:nn:ss', Now);
  end;

  procedure Emit(const Line: string);
  const
    Prefix = '> ';
  begin
    WriteLn(Prefix, Stamp, ' ', Line);
  end;

begin
  Emit(Format(Fmt, Args));
end;

procedure Untyped(var Buffer; const Data; out Size: Integer);
begin
  Size := 0;
end;

function Compare(A, B: Integer): Integer;
begin
  if A < B then Exit(-1);
  if A > B then Exit(1);
  Result := 0;
end;

procedure Sort(var Items: array of Integer; Compare: TCompareFunc);
var
  I, J, T: Integer;
begin
  for I := Low(Items) to High(Items) - 1 do
    for J := I + 1 to High(Items) do
      if Assigned(Compare) and (Compare(Items[I], Items[J]) > 0) or not Assigned(Compare) and (Items[I] > Items[J]) then
      begin
        T := Items[I];
        Items[I] := Items[J];
        Items[J] := T;
      end;
end;

procedure Fill(const Value: Integer; Count: NativeInt);
begin
  Helper;
end;

procedure Helper;
begin
end;

end.
