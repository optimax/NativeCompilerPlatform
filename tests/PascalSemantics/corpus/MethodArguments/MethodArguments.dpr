program MethodArguments;

{ A routine's name given to a call's parameter (TO-DO-PAS "Native Pascal: Methods as Arguments of Overloaded Routines"):
  where no overload of it is called without arguments it is not a value of its result's type, so that a routine that
  is not overloaded and takes that type reports E2035, and so do overloads that take neither the routine nor its call,
  the call's own error, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2250 for a Lone Routine Declared overload"),
  and overloads that take it as two procedural types alike E2251; a function called without arguments (one overload of
  it), and the routine given to the overload whose procedural parameter takes it, report nothing. }

uses
  SysUtils;

type
  TConvert = function(const S: string): string of object;
  TOtherConvert = function(const S: string): string of object;

  TConverter = class
    function Upper(const S: string): string;
    function Name: string;
    function Title: string; overload;
    function Title(const Prefix: string): string; overload;
  end;

function TConverter.Upper(const S: string): string;
begin
  Result := UpperCase(S);
end;

function TConverter.Name: string;
begin
  Result := 'converter';
end;

function TConverter.Title: string;
begin
  Result := 'title';
end;

function TConverter.Title(const Prefix: string): string;
begin
  Result := Prefix + 'title';
end;

function Single(const S: string): string;
begin
  Result := S;
end;

function Pick(const S, Prefix: string): string; overload;
begin
  Result := Prefix + S;
end;

function Pick(const S: string; Count: Integer): string; overload;
begin
  Result := S;
end;

function Both(const S: string; Convert: TConvert): string; overload;
begin
  Result := Convert(S);
end;

function Both(const S: string; Convert: TOtherConvert): string; overload;
begin
  Result := Convert(S);
end;

function Chosen(const S, Prefix: string): string; overload;
begin
  Result := Prefix + S;
end;

function Chosen(const S: string; Convert: TConvert): string; overload;
begin
  Result := Convert(S);
end;

var
  C: TConverter;
  S: string;

begin
  C := TConverter.Create;
  S := Single(C.Upper);
  S := Pick('a', C.Upper);
  S := Both('a', C.Upper);
  S := Single(C.Name);
  S := Pick('a', C.Name);
  S := Pick('a', C.Title);
  S := Chosen('a', C.Upper);
  S := Chosen('a', C.Name);
end.
