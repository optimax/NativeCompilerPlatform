program ClassReferences;
{ Class references and class methods: TClass and class of T; ClassName, ClassType, ClassParent, ClassNameIs, InheritsFrom;
  a virtual constructor called through a class reference making an object of the class it refers to, and a static one
  (TObject.Create through TClass) making one of that class without running its own constructor; class methods virtual
  and static, called on a type, a reference and an object, and bare in a method (Self's class); inherited in a class
  method; class vars; a class constructor run before the main block and a class destructor after it; ToString, Equals
  and GetHashCode; and SysUtils' FreeAndNil. }
uses
  SysUtils;

type
  TAnimal = class
  private
    class var FCount: Integer;
  public
    Name: string;
    constructor Create(const AName: string); virtual;
    class constructor Setup;
    class destructor Teardown;
    class function Kind: string; virtual;
    class function Describe: string;
    class function Count: Integer; static;
    function ToString: string; override;
  end;

  TAnimalClass = class of TAnimal;

  TDog = class(TAnimal)
    constructor Create(const AName: string); override;
    class function Kind: string; override;
  end;

  TPuppy = class(TDog)
    class function Kind: string; override;
  end;

  TCat = class(TAnimal)
  end;

constructor TAnimal.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
  Inc(FCount);
end;

class constructor TAnimal.Setup;
begin
  WriteLn('setup');
  FCount := 100;
end;

class destructor TAnimal.Teardown;
begin
  WriteLn('teardown ', FCount);
end;

class function TAnimal.Kind: string;
begin
  Result := 'animal';
end;

class function TAnimal.Describe: string;
begin
  Result := ClassName + ' is a ' + Kind;
end;

class function TAnimal.Count: Integer;
begin
  Result := FCount;
end;

function TAnimal.ToString: string;
begin
  Result := Name + ' the ' + Kind;
end;

constructor TDog.Create(const AName: string);
begin
  inherited Create(AName + '!');
end;

class function TDog.Kind: string;
begin
  Result := 'dog';
end;

class function TPuppy.Kind: string;
begin
  Result := 'puppy, a ' + inherited Kind;
end;

function Make(AClass: TAnimalClass; const AName: string): TAnimal;
begin
  Result := AClass.Create(AName);
end;

var
  C: TClass;
  A: TAnimalClass;
  Pet, Other: TAnimal;
  O: TObject;

begin
  WriteLn(TAnimal.Count);
  Pet := Make(TDog, 'Rex');
  WriteLn(Pet.ClassName, ' ', Pet.Name, ' ', Pet.ToString, ' ', TAnimal.Count);
  Other := Make(TCat, 'Tom');
  WriteLn(Other.ClassName, ' ', Other.Name, ' ', Other.ToString);
  A := TPuppy;
  Pet.Free;
  Pet := A.Create('Bit');
  WriteLn(Pet.ClassName, ' ', Pet.Name, ' ', A.Kind, ' ', A.Describe, ' ', Pet.Kind);
  WriteLn(TDog.Describe, ' ', TCat.Describe, ' ', TAnimal.Count);
  C := Pet.ClassType;
  WriteLn(C.ClassName, ' ', C.ClassParent.ClassName, ' ', C.ClassParent.ClassParent.ClassParent.ClassName, ' ',
    C.ClassParent.ClassParent.ClassParent.ClassParent = nil);
  WriteLn(C = TPuppy, ' ', C = TDog, ' ', C.InheritsFrom(TAnimal), ' ', C.InheritsFrom(TCat), ' ', TPuppy.InheritsFrom(TPuppy));
  WriteLn(Pet.ClassNameIs('tpuppy'), ' ', Pet.ClassNameIs('TDog'));
  O := TObject.Create;
  WriteLn(O.ToString, ' ', O.Equals(O), ' ', O.Equals(Pet), ' ', O.GetHashCode = O.GetHashCode);
  C := TDog;
  O.Free;
  O := C.Create;
  WriteLn(O.ClassName, ' ', (O as TAnimal).Name = '');
  FreeAndNil(O);
  WriteLn(O = nil);
  FreeAndNil(Pet);
  FreeAndNil(Other);
  WriteLn(Assigned(Pet), ' ', Assigned(Other));
end.

(* Output:
setup
100
TDog Rex! Rex! the dog 101
TCat Tom Tom the animal
TPuppy Bit! puppy, a dog TPuppy is a puppy, a dog puppy, a dog
TDog is a dog TCat is a animal 103
TPuppy TDog TObject TRUE
TRUE FALSE TRUE FALSE TRUE
TRUE FALSE
TObject TRUE FALSE TRUE
TDog TRUE
TRUE
FALSE FALSE
teardown 103
*)
