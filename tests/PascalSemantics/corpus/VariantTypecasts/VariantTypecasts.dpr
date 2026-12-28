program VariantTypecasts;

{ A Variant cast to a type, as dcc64 37.0 casts it (TO-DO-PAS "Native Pascal: E2089 for Char of a Variant"): E2089 to a
  character type, a subrange or a distinct type of one too, a class, a class reference, a set, a dynamic array, an
  interface other than IInterface and IDispatch, a typed pointer; an integer, a real, a Boolean, an enumeration, a
  string, an untyped Pointer, IInterface and IDispatch take it. An OleVariant as a Variant. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TSet = set of 0..7;
  TLetter = 'a'..'z';
  TMyChar = type Char;
  TObj = class end;
  TObjClass = class of TObj;
  TDyn = array of Integer;
  IFoo = interface
    ['{11111111-2222-3333-4444-555555555555}']
  end;

var
  V: Variant;
  OV: OleVariant;
  I: Integer;
  S: string;
begin
  V := 1;
  OV := 1;
  I := Integer(V);
  I := Ord(Byte(V));
  I := Ord(Boolean(V));
  I := Ord(TE(V));
  I := Round(Double(V));
  S := string(V);
  I := Ord(Char(V));
  I := Ord(AnsiChar(V));
  I := Ord(WideChar(V));
  I := Ord(TLetter(V));
  I := Ord(TMyChar(V));
  if TObj(V) = nil then;
  if TObjClass(V) = nil then;
  if TSet(V) = [] then;
  if TDyn(V) = nil then;
  if IFoo(V) = nil then;
  if PChar(V) = nil then;
  if PInteger(V) = nil then;
  if Char(V + 1) = 'a' then;
  I := Ord(Char(OV));
  if TObj(OV) = nil then;
  if Pointer(V) = nil then;
  if IInterface(V) = nil then;
  if IDispatch(V) = nil then;
  WriteLn(I, S);
end.
