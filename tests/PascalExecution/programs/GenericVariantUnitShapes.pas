unit GenericVariantUnitShapes;
{ Generic records with a variant part, for GenericVariantUnit: TShape<T> of fields alone, TVal<T> with methods before its
  variant part, and a generic method giving a TShape<T>; the unit's own instances at Word and Byte. }

interface

type
  TShape<T> = record
    Tag: T;
    case Kind: Byte of
      0: (Radius: Double);
      1: (Width, Height: Integer);
      2: (Letter: AnsiChar; Code: Word);
  end;

  TVal<T> = record
    Name: T;
    function Area: Int64;
    procedure SetWide(AValue: Int64);
    case Integer of
      0: (I: Int64);
      1: (C: AnsiChar);
      2: (Bytes: array[0..3] of Byte);
  end;

  TMaker = record
    class function Shape<T>(const ATag: T; AWidth, AHeight: Integer): TShape<T>; static;
  end;

function Off(Base, P: Pointer): NativeInt;
procedure UnitShapes;

implementation

function Off(Base, P: Pointer): NativeInt;
begin
  Result := PByte(P) - PByte(Base);
end;

function TVal<T>.Area: Int64;
begin
  Result := I * 2 + SizeOf(Name);
end;

procedure TVal<T>.SetWide(AValue: Int64);
begin
  I := AValue;
end;

class function TMaker.Shape<T>(const ATag: T; AWidth, AHeight: Integer): TShape<T>;
begin
  Result.Tag := ATag;
  Result.Kind := 1;
  Result.Width := AWidth;
  Result.Height := AHeight;
end;

procedure UnitShapes;
var
  S: TShape<Word>;
  V: TVal<Byte>;
begin
  S := TMaker.Shape<Word>(9, 2, 3);
  WriteLn('unit Shape<Word> ', SizeOf(S), ' ', Off(@S, @S.Kind), ' ', Off(@S, @S.Radius), ' ', Off(@S, @S.Width), ' ',
    Off(@S, @S.Letter), ' ', Off(@S, @S.Code), ' ', S.Tag, ' ', S.Width * S.Height);
  FillChar(V, SizeOf(V), 0);
  V.Name := 5;
  V.SetWide(21);
  WriteLn('unit Val<Byte> ', SizeOf(V), ' ', Off(@V, @V.I), ' ', Off(@V, @V.C), ' ', Off(@V, @V.Bytes), ' ', V.Area, ' ', V.Bytes[0]);
end;

end.
