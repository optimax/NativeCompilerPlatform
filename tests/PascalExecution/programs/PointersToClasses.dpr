program PointersToClasses;

{ An untyped pointer assigned to a class and to a class reference (TO-DO-PAS "npas: Untyped Pointers Assigned to Classes
  and Class References"), as Delphi takes it: TList's items to variables, to parameters and to a function's result, a
  class reference kept as a pointer, a typed pointer too, which Delphi takes for a class reference (not for a class), nil;
  overloads of a class and of a pointer chosen as dcc64 chooses them. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TAnimal = class
  public
    function Name: string; virtual;
  end;

  TDog = class(TAnimal)
  public
    function Name: string; override;
  end;

  TAnimalClass = class of TAnimal;

function TAnimal.Name: string;
begin
  Result := 'animal';
end;

function TDog.Name: string;
begin
  Result := 'dog';
end;

procedure Show(A: TAnimal);
begin
  Writeln('Show ', A.Name);
end;

procedure ShowClass(C: TAnimalClass);
begin
  Writeln('ShowClass ', C.ClassName);
end;

procedure Pick(O: TObject); overload;
begin
  Writeln('Pick(TObject) ', O.ClassName);
end;

procedure Pick(P: Pointer); overload;
begin
  Writeln('Pick(Pointer) ', P <> nil);
end;

procedure Take(O: TObject); overload;
begin
  Writeln('Take(TObject) ', O.ClassName);
end;

procedure Take(I: Integer); overload;
begin
  Writeln('Take(Integer) ', I);
end;

function FirstOf(L: TList): TAnimal;
begin
  Result := L.First;
end;

function ClassOf(P: Pointer): TAnimalClass;
begin
  Result := P;
end;

var
  L: TList;
  A: TAnimal;
  C: TAnimalClass;
  P: Pointer;
  O: TObject;
  I: Integer;
begin
  L := TList.Create;
  L.Add(TDog.Create);
  L.Add(TAnimal.Create);
  A := L.First;
  Writeln(A.Name, ' ', FirstOf(L).Name);
  A := L[1];
  Writeln(A.Name);
  Show(L.Last);
  P := TDog;
  C := P;
  Writeln(C.ClassName, ' ', ClassOf(P).ClassName);
  ShowClass(P);
  P := TAnimal;
  C := PByte(P);
  Writeln('a typed pointer to a class reference ', C.ClassName);
  P := TDog;
  A := ClassOf(P).Create;
  Writeln(A.Name);
  A.Free;
  P := L.First;
  O := P;
  Pick(P);
  Pick(O);
  Take(P);
  Take(O);
  P := nil;
  A := P;
  C := P;
  Writeln(A = nil, ' ', C = nil);
  for I := 0 to L.Count - 1 do
  begin
    A := L[I];
    A.Free;
  end;
  L.Free;
  Writeln('done');
end.

(* Output:
dog dog
animal
Show animal
TDog TDog
ShowClass TDog
a typed pointer to a class reference TAnimal
dog
Pick(Pointer) TRUE
Pick(TObject) TDog
Take(TObject) TDog
Take(TObject) TDog
TRUE TRUE
done
*)
