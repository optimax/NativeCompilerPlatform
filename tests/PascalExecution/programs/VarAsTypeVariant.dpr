program VarAsTypeVariant;

{ VarAsType to varVariant, as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarAsType to varVariant"): an
  EVariantTypeCastError naming the variant's kind and Variant, whatever the kind. A Dispatch is left out: npas's is an
  Unknown (the Language Reference, section 16, item 3). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure AsVariant(const Name: string; const V: Variant);
var
  R: Variant;
begin
  Write(Name, ':');
  try
    R := VarAsType(V, varVariant);
    Write(' ', VarType(R), ' ', VarToStr(R));
  except
    on E: Exception do
      Write(' ', E.ClassName, ' ', E.Message);
  end;
  WriteLn;
end;

var
  U: IInterface;
  A: AnsiString;
begin
  AsVariant('Empty', Unassigned);
  AsVariant('Null', Null);
  AsVariant('SmallInt', SmallInt(-5));
  AsVariant('Integer', Integer(100000));
  AsVariant('Single', Single(1.5));
  AsVariant('Double', 1.5);
  AsVariant('Currency', Currency(2.5));
  AsVariant('Date', TDateTime(3));
  AsVariant('OleStr', WideString('w'));
  AsVariant('Error', VarAsError(5));
  AsVariant('Boolean', True);
  AsVariant('ShortInt', ShortInt(-3));
  AsVariant('Byte', Byte(200));
  AsVariant('Word', Word(60000));
  AsVariant('LongWord', Cardinal(4000000000));
  AsVariant('Int64', Int64(-5000000000));
  AsVariant('UInt64', UInt64(10000000000));
  AsVariant('string', 'abc');
  A := 'a';
  AsVariant('AnsiString', A);
  U := TInterfacedObject.Create;
  AsVariant('Unknown', U);
  AsVariant('Integer array', VarArrayCreate([0, 1], varInteger));
  AsVariant('Variant array', VarArrayCreate([0, 1], varVariant));
end.

(* Output:
Empty: EVariantTypeCastError Could not convert variant of type (Empty) into type (Variant)
Null: EVariantTypeCastError Could not convert variant of type (Null) into type (Variant)
SmallInt: EVariantTypeCastError Could not convert variant of type (Smallint) into type (Variant)
Integer: EVariantTypeCastError Could not convert variant of type (Integer) into type (Variant)
Single: EVariantTypeCastError Could not convert variant of type (Double) into type (Variant)
Double: EVariantTypeCastError Could not convert variant of type (Currency) into type (Variant)
Currency: EVariantTypeCastError Could not convert variant of type (Currency) into type (Variant)
Date: EVariantTypeCastError Could not convert variant of type (Date) into type (Variant)
OleStr: EVariantTypeCastError Could not convert variant of type (OleStr) into type (Variant)
Error: EVariantTypeCastError Could not convert variant of type (Error) into type (Variant)
Boolean: EVariantTypeCastError Could not convert variant of type (Boolean) into type (Variant)
ShortInt: EVariantTypeCastError Could not convert variant of type (ShortInt) into type (Variant)
Byte: EVariantTypeCastError Could not convert variant of type (Byte) into type (Variant)
Word: EVariantTypeCastError Could not convert variant of type (Word) into type (Variant)
LongWord: EVariantTypeCastError Could not convert variant of type (Cardinal) into type (Variant)
Int64: EVariantTypeCastError Could not convert variant of type (Int64) into type (Variant)
UInt64: EVariantTypeCastError Could not convert variant of type (UInt64) into type (Variant)
string: EVariantTypeCastError Could not convert variant of type (UnicodeString) into type (Variant)
AnsiString: EVariantTypeCastError Could not convert variant of type (String) into type (Variant)
Unknown: EVariantTypeCastError Could not convert variant of type (Unknown) into type (Variant)
Integer array: EVariantTypeCastError Could not convert variant of type (Array Integer) into type (Variant)
Variant array: EVariantTypeCastError Could not convert variant of type (Array Variant) into type (Variant)
*)
