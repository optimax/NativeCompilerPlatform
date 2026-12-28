program GenericVariantUnit;
{ A unit's generic records with a variant part, instanced by the unit and by its program at other types, built from the unit's
  source and against its .nlib alike (TO-DO-PAS "Platform: A Generic Record's Variant Part as a Template"): such a record stays
  compiled per instance (the generics draft, Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3), its
  instances' sizes, offsets and values dcc64 37.0's, a variant part starting where 4 allows after the fixed fields, its
  methods and a generic method giving an instance from the unit's code. The output is dcc64 37.0's, which compiles the unit
  apart. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericVariantUnitShapes;

procedure ProgramShapes;
var
  S1: TShape<Byte>;
  S2: TShape<string>;
  S8: TShape<Int64>;
  V2: TVal<string>;
  V8: TVal<Int64>;
begin
  S1.Tag := 1; S1.Kind := 2; S1.Letter := 'q'; S1.Code := 700;
  WriteLn('Shape<Byte> ', SizeOf(S1), ' ', Off(@S1, @S1.Kind), ' ', Off(@S1, @S1.Radius), ' ', Off(@S1, @S1.Width), ' ',
    Off(@S1, @S1.Height), ' ', Off(@S1, @S1.Letter), ' ', Off(@S1, @S1.Code), ' ', S1.Tag, ' ', S1.Letter, ' ', S1.Code);
  S2 := TMaker.Shape<string>('rect', 4, 5);
  WriteLn('Shape<string> ', SizeOf(S2), ' ', Off(@S2, @S2.Kind), ' ', Off(@S2, @S2.Radius), ' ', Off(@S2, @S2.Width), ' ',
    Off(@S2, @S2.Letter), ' ', Off(@S2, @S2.Code), ' ', S2.Tag, ' ', S2.Kind, ' ', S2.Width * S2.Height);
  S2.Kind := 0; S2.Radius := 1.25;
  WriteLn('Shape<string> radius ', S2.Radius:0:2, ' ', S2.Tag);
  S8.Tag := 1234567890123; S8.Kind := 0; S8.Radius := 0.5;
  WriteLn('Shape<Int64> ', SizeOf(S8), ' ', Off(@S8, @S8.Kind), ' ', Off(@S8, @S8.Radius), ' ', Off(@S8, @S8.Width), ' ',
    Off(@S8, @S8.Letter), ' ', Off(@S8, @S8.Code), ' ', S8.Tag, ' ', S8.Radius:0:1);
  FillChar(V8, SizeOf(V8), 0);
  V8.Name := 8;
  V8.SetWide($0102030405060708);
  WriteLn('Val<Int64> ', SizeOf(V8), ' ', Off(@V8, @V8.I), ' ', Off(@V8, @V8.C), ' ', Off(@V8, @V8.Bytes), ' ', V8.Bytes[0], ' ',
    V8.Bytes[3], ' ', Ord(V8.C), ' ', V8.Area);
  V2.Name := 'name';
  V2.SetWide(40);
  WriteLn('Val<string> ', SizeOf(V2), ' ', Off(@V2, @V2.I), ' ', Off(@V2, @V2.C), ' ', Off(@V2, @V2.Bytes), ' ', V2.Name, ' ', V2.Area);
end;

begin
  try
    UnitShapes;
    ProgramShapes;
    UnitShapes;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Libraries: GenericVariantUnitShapes *)
(* Output:
unit Shape<Word> 16 4 8 8 5 6 9 6
unit Val<Byte> 16 8 4 4 43 0
Shape<Byte> 16 4 8 8 12 5 6 1 q 700
Shape<string> 24 8 16 12 9 10 rect 1 20
Shape<string> radius 1.25 rect
Shape<Int64> 24 8 16 12 9 10 1234567890123 0.5
Val<Int64> 16 8 8 8 8 5 8 145247719580765720
Val<string> 16 8 8 8 name 88
unit Shape<Word> 16 4 8 8 5 6 9 6
unit Val<Byte> 16 8 4 4 43 0
*)
