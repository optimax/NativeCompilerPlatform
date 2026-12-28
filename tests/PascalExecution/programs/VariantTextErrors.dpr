program VariantTextErrors;

{ The type a variant's text conversion that fails names, as dcc64 37.0's EVariantTypeCastError names it (TO-DO-PAS
  "Native Pascal: The Type a Variant's Text Conversion Error Names"): Null (while NullStrictConvert is True) converted to
  a string or a WideString, written, or VarAsType to varUString or varOleStr names OleStr, to an AnsiString, a
  RawByteString, a UTF8String or a short string, or VarAsType to varString, names String; a variant array or an
  interface converted to any string type or string kind names OleStr. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TIntf = class(TInterfacedObject)
  end;

var
  V: Variant;
  O: OleVariant;
  Title: string;

procedure Report(const E: Exception);
begin
  WriteLn(Title, ': ', E.ClassName, ': ', E.Message);
end;

procedure TakeStr(const S: string); begin WriteLn(Title, ': param ', S); end;
procedure TakeAnsi(const S: AnsiString); begin WriteLn(Title, ': param ', S); end;
procedure TakeWide(const S: WideString); begin WriteLn(Title, ': param ', S); end;
procedure TakeShort(const S: ShortString); begin WriteLn(Title, ': param ', S); end;

procedure Conversions(const Name: string);
var
  S: string;
  A: AnsiString;
  W: WideString;
  SS: ShortString;
  S10: string[10];
  R: RawByteString;
  U8: UTF8String;
begin
  Title := Name + ' to string'; try S := V; WriteLn(Title, ': ', S); except on E: Exception do Report(E); end;
  Title := Name + ' to AnsiString'; try A := V; WriteLn(Title, ': ', A); except on E: Exception do Report(E); end;
  Title := Name + ' to WideString'; try W := V; WriteLn(Title, ': ', W); except on E: Exception do Report(E); end;
  Title := Name + ' to ShortString'; try SS := V; WriteLn(Title, ': ', SS); except on E: Exception do Report(E); end;
  Title := Name + ' to string[10]'; try S10 := V; WriteLn(Title, ': ', S10); except on E: Exception do Report(E); end;
  Title := Name + ' to RawByteString'; try R := V; WriteLn(Title, ': ', R); except on E: Exception do Report(E); end;
  Title := Name + ' to UTF8String'; try U8 := V; WriteLn(Title, ': ', U8); except on E: Exception do Report(E); end;
  Title := Name + ' string param'; try TakeStr(V); except on E: Exception do Report(E); end;
  Title := Name + ' AnsiString param'; try TakeAnsi(V); except on E: Exception do Report(E); end;
  Title := Name + ' WideString param'; try TakeWide(V); except on E: Exception do Report(E); end;
  Title := Name + ' ShortString param'; try TakeShort(V); except on E: Exception do Report(E); end;
  Title := Name + ' string(V)'; try S := string(V); WriteLn(Title, ': ', S); except on E: Exception do Report(E); end;
  Title := Name + ' AnsiString(V)'; try A := AnsiString(V); WriteLn(Title, ': ', A); except on E: Exception do Report(E); end;
  Title := Name + ' VarToStr'; try S := VarToStr(V); WriteLn(Title, ': [', S, ']'); except on E: Exception do Report(E); end;
  Title := Name + ' Write'; try Write(Title, ': '); WriteLn(V); except on E: Exception do Report(E); end;
  Title := Name + ' S + V'; try S := 'x' + V; WriteLn(Title, ': ', S); except on E: Exception do Report(E); end;
  Title := Name + ' VarAsType UString'; try V := VarAsType(V, varUString); WriteLn(Title, ': ', VarTypeAsText(VarType(V))); except on E: Exception do Report(E); end;
end;

procedure Kinds(const Name: string);
begin
  Title := Name + ' VarAsType OleStr'; try O := VarAsType(V, varOleStr); WriteLn(Title, ': ', VarTypeAsText(VarType(O))); except on E: Exception do Report(E); end;
  Title := Name + ' VarAsType String'; try O := VarAsType(V, varString); WriteLn(Title, ': ', VarTypeAsText(VarType(O))); except on E: Exception do Report(E); end;
  Title := Name + ' VarAsType UString'; try O := VarAsType(V, varUString); WriteLn(Title, ': ', VarTypeAsText(VarType(O))); except on E: Exception do Report(E); end;
end;

begin
  NullStrictConvert := True;
  V := Null; Kinds('Null');
  V := VarArrayOf([1, 2]); Kinds('Array');
  V := VarArrayCreate([0, 1], varInteger); Kinds('IntArray');
  V := IInterface(TIntf.Create); Kinds('Unknown');
  V := Null; Conversions('Null');
  V := VarArrayOf([1, 2]); Conversions('Array');
  V := IInterface(TIntf.Create); Conversions('Unknown');
  NullStrictConvert := False;
  V := Null; Conversions('Null loose');
end.

(* Output:
Null VarAsType OleStr: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null VarAsType String: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Array VarAsType OleStr: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array VarAsType String: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
IntArray VarAsType OleStr: EVariantTypeCastError: Could not convert variant of type (Array Integer) into type (OleStr)
IntArray VarAsType String: EVariantTypeCastError: Could not convert variant of type (Array Integer) into type (OleStr)
IntArray VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Array Integer) into type (OleStr)
Unknown VarAsType OleStr: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown VarAsType String: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Null to string: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null to AnsiString: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null to WideString: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null to ShortString: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null to string[10]: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null to RawByteString: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null to UTF8String: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null string param: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null AnsiString param: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null WideString param: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null ShortString param: EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null string(V): EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null AnsiString(V): EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
Null VarToStr: []
Null Write: Null Write: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null S + V: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Null VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
Array to string: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to AnsiString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to WideString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to ShortString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to string[10]: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to RawByteString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array to UTF8String: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array string param: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array AnsiString param: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array WideString param: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array ShortString param: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array string(V): EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array AnsiString(V): EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array VarToStr: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array Write: Array Write: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Array S + V: EVariantInvalidOpError: Invalid variant operation
Array VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
Unknown to string: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to AnsiString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to WideString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to ShortString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to string[10]: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to RawByteString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown to UTF8String: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown string param: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown AnsiString param: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown WideString param: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown ShortString param: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown string(V): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown AnsiString(V): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown VarToStr: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown Write: Unknown Write: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Unknown S + V: EVariantInvalidOpError: Invalid variant operation
Unknown VarAsType UString: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
Null loose to string: 
Null loose to AnsiString: 
Null loose to WideString: 
Null loose to ShortString: 
Null loose to string[10]: 
Null loose to RawByteString: 
Null loose to UTF8String: 
Null loose string param: param 
Null loose AnsiString param: param 
Null loose WideString param: param 
Null loose ShortString param: param 
Null loose string(V): 
Null loose AnsiString(V): 
Null loose VarToStr: []
Null loose Write: 
Null loose S + V: 
Null loose VarAsType UString: UnicodeString
*)
