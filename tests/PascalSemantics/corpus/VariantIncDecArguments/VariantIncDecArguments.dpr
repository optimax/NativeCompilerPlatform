program VariantIncDecArguments;
{ Inc and Dec of a Variant (TO-DO-PAS "Native Pascal: Inc and Dec of a Variant"), checked as dcc64 37.0 checks them: an
  amount of any type a variant takes (a string, a character, a Boolean, a dynamic array, a Variant, an OleVariant); E2008
  for nil, a pointer, a record and an object, and for a Variant amount of an integer, a typed pointer, a character and an
  enumeration; E2064 for Inc of an expression; E2029 at the comma before a third argument, as of an integer's. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TR = record
    X: Integer;
  end;

var
  V: Variant;
  O: OleVariant;
  R: TR;
  P: Pointer;
  Obj: TObject;
  C: Char;
  S: string;
  B: Boolean;
  A: array of Integer;
  I: Integer;
  PI: PInteger;
  E: (One, Two);

begin
  Inc(V, 'a');
  Inc(V, S);
  Inc(V, C);
  Inc(V, B);
  Inc(V, A);
  Inc(O, V);
  Inc(V, O);
  Dec(V, 'a');
  Dec(O);
  Inc(V, nil);
  Inc(V, P);
  Inc(V, R);
  Dec(V, Obj);
  Inc(I, V);
  Inc(PI, V);
  Dec(C, V);
  Inc(E, V);
  Inc(V + 1);
  Inc(V, 1, 2);
end.
