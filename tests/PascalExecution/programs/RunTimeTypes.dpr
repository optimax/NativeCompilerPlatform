program RunTimeTypes;
{ Attributes and run-time type information (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"): custom
  attributes on a class, its fields, methods, properties and parameters, on an enumeration and its members and on a
  record, which compile and are kept only by the compiler; TypeInfo's kinds, names and ordinal ranges of System's types
  and of a program's own (an alias's is its type's, a distinct type's its own); one type's information is one pointer;
  System.TypInfo's GetTypeName, GetTypeData, GetEnumName and GetEnumValue, of an enumeration, a subrange of it, Boolean
  and Integer; TypeInfo of a generic class's and a generic routine's type parameter, each instance its type argument's,
  the routine called without parentheses too, and a subrange's and a distinct type's (TCount, TDateTime) their own (TO-DO-PAS
  "Native Pascal: Generic Instances of Distinct Types");
  ClassName, ClassType, ClassParent, InheritsFrom and ClassNameIs; and loops that count a PChar's and a PAnsiChar's
  characters to their #0, which LLVM's optimizer makes calls of wcslen and strlen. }
uses
  System.TypInfo;

type
  TableAttribute = class(TCustomAttribute)
  private
    FName: string;
  public
    constructor Create(const Name: string); overload;
    constructor Create(const Name: string; Version: Integer); overload;
  end;

  ColumnAttribute = class(TCustomAttribute)
  end;

  [Column] TColor = (Red, [Column] Green, Blue);
  TShade = Green..Blue;
  TMyInt = Integer;
  TCount = type Integer;
  TBits = set of 0..15;
  TPair = record
    [Column] A, B: Integer;
  end;
  TPairs = array of TPair;
  TCallback = procedure(X: Integer);
  TNotify = procedure of object;
  TAction = reference to procedure;
  IShape = interface
  end;

  [Table('animals', 2)]
  TAnimal = class
  private
    [Column] FName: string;
  public
    [Table('legs')] function Legs: Integer; virtual;
    [Column] property Name: string read FName write FName;
    procedure Rename(const [Ref] NewName: string);
  end;

  [Table('dogs')]
  TDog = class(TAnimal)
  public
    function Legs: Integer; override;
  end;

  TAnimalClass = class of TAnimal;

  TBox<T> = class
    function Describe: string;
  end;

constructor TableAttribute.Create(const Name: string);
begin
  FName := Name;
end;

constructor TableAttribute.Create(const Name: string; Version: Integer);
begin
  FName := Name;
end;

function TAnimal.Legs: Integer;
begin
  Result := 0;
end;

procedure TAnimal.Rename(const [Ref] NewName: string);
begin
  FName := NewName;
end;

function TDog.Legs: Integer;
begin
  Result := 4;
end;

function KindName(Info: PTypeInfo): string;
begin
  Result := GetEnumName(TypeInfo(TTypeKind), Ord(Info^.Kind));
end;

function TBox<T>.Describe: string;
begin
  Result := GetTypeName(TypeInfo(T)) + ':' + KindName(TypeInfo(T));
end;

function Named<T>: string;
begin
  Result := string(PTypeInfo(TypeInfo(T))^.Name);
end;

procedure Show(Info: PTypeInfo);
begin
  WriteLn(GetTypeName(Info), ' ', KindName(Info), ' ', GetTypeData(Info)^.MinValue, ' ', GetTypeData(Info)^.MaxValue);
end;

{ The characters before a #0: loops LLVM's optimizer makes wcslen's and strlen's calls. }
function WideLength(P: PChar): Integer;
begin
  Result := 0;
  while P^ <> #0 do
  begin
    Inc(P);
    Inc(Result);
  end;
end;

function NarrowLength(P: PAnsiChar): Integer;
var
  Start: PAnsiChar;
begin
  Start := P;
  while P^ <> #0 do
    Inc(P);
  Result := P - Start;
end;

var
  Info: PTypeInfo;
  Animal: TAnimal;
  AnimalClass: TAnimalClass;
  Shade: TShade;
  Text: AnsiString;
  Wide, Empty: string;
begin
  Show(TypeInfo(Integer));
  Show(TypeInfo(Byte));
  Show(TypeInfo(ShortInt));
  Show(TypeInfo(Char));
  Show(TypeInfo(AnsiChar));
  Show(TypeInfo(Boolean));
  Show(TypeInfo(TColor));
  Show(TypeInfo(TShade));
  Show(TypeInfo(TMyInt));
  Show(TypeInfo(TCount));
  WriteLn(GetTypeData(TypeInfo(Int64))^.MinInt64Value, ' ', GetTypeData(TypeInfo(Int64))^.MaxInt64Value, ' ', KindName(TypeInfo(Int64)));
  Show(TypeInfo(Double));
  Show(TypeInfo(string));
  Show(TypeInfo(AnsiString));
  Show(TypeInfo(ShortString));
  Show(TypeInfo(TBits));
  Show(TypeInfo(TPair));
  Show(TypeInfo(TPairs));
  Show(TypeInfo(TCallback));
  Show(TypeInfo(TNotify));
  Show(TypeInfo(TAction));
  Show(TypeInfo(IShape));
  Show(TypeInfo(TAnimal));
  Show(TypeInfo(TAnimalClass));
  Show(TypeInfo(Pointer));

  WriteLn(TypeInfo(TColor) = TypeInfo(TColor), ' ', TypeInfo(TMyInt) = TypeInfo(Integer), ' ', TypeInfo(TCount) = TypeInfo(Integer));
  Info := TypeInfo(TColor);
  WriteLn(Info^.Name, ' ', GetEnumName(Info, Ord(Blue)), ' ', GetEnumName(Info, 3) = '', ' ', GetEnumValue(Info, 'green'), ' ', GetEnumValue(Info, 'Purple'));
  Shade := Blue;
  WriteLn(GetEnumName(TypeInfo(TShade), Ord(Shade)), ' ', GetEnumName(TypeInfo(TShade), 0) = '', ' ', GetEnumValue(TypeInfo(TShade), 'GREEN'));
  WriteLn(GetEnumName(TypeInfo(Boolean), Ord(True)), ' ', GetEnumValue(TypeInfo(Boolean), 'false'));
  WriteLn(GetEnumName(TypeInfo(Integer), -305), ' ', GetEnumValue(TypeInfo(Integer), '+77'), ' ', GetEnumValue(TypeInfo(Integer), '7x'));

  WriteLn(TBox<Integer>.Create.Describe, ' ', TBox<TColor>.Create.Describe, ' ', TBox<string>.Create.Describe, ' ', TBox<TDog>.Create.Describe);
  WriteLn(Named<Double>, ' ', Named<TAnimal>, ' ', Named<IShape>, ' ', Named<TShade>, ' ', Named<TCount>, ' ', TBox<TCount>.Create.Describe, ' ', TBox<TDateTime>.Create.Describe);

  Animal := TDog.Create;
  Animal.Name := 'Rex';
  Animal.Rename(Animal.Name + '!');
  AnimalClass := TAnimalClass(Animal.ClassType);
  WriteLn(Animal.Name, ' ', Animal.Legs, ' ', Animal.ClassName, ' ', AnimalClass.ClassName, ' ', Animal.ClassParent.ClassName, ' ', Animal.ClassParent.ClassParent.ClassName);
  WriteLn(Animal.InheritsFrom(TAnimal), ' ', TAnimal.InheritsFrom(TDog), ' ', Animal.ClassNameIs('tdog'), ' ', Animal.ClassNameIs('TAnimal'), ' ', TObject.ClassParent = nil);
  Animal.Free;

  Text := 'narrow';
  Wide := 'wide characters';
  Empty := '';
  WriteLn(WideLength(PChar(Wide)), ' ', NarrowLength(PAnsiChar(Text)), ' ', WideLength(PChar(Empty)));
end.
(* Output:
Integer tkInteger -2147483648 2147483647
Byte tkInteger 0 255
ShortInt tkInteger -128 127
Char tkWChar 0 65535
AnsiChar tkChar 0 255
Boolean tkEnumeration 0 1
TColor tkEnumeration 0 2
TShade tkEnumeration 1 2
Integer tkInteger -2147483648 2147483647
TCount tkInteger -2147483648 2147483647
-9223372036854775808 9223372036854775807 tkInt64
Double tkFloat 0 0
string tkUString 0 0
AnsiString tkLString 0 0
ShortString tkString 0 0
TBits tkSet 0 0
TPair tkRecord 0 0
TPairs tkDynArray 0 0
TCallback tkProcedure 0 0
TNotify tkMethod 0 0
TAction tkInterface 0 0
IShape tkInterface 0 0
TAnimal tkClass 0 0
TAnimalClass tkClassRef 0 0
Pointer tkPointer 0 0
TRUE TRUE FALSE
TColor Blue TRUE 1 -1
Blue TRUE 1
True 0
-305 77 -1
Integer:tkInteger TColor:tkEnumeration string:tkUString TDog:tkClass
Double TAnimal IShape TShade TCount TCount:tkInteger TDateTime:tkFloat
Rex! 4 TDog TDog TAnimal TObject
TRUE FALSE TRUE FALSE TRUE
15 6 0
*)
