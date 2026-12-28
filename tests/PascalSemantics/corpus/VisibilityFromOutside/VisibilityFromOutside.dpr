program VisibilityFromOutside;

{ Members of a class of another unit used in its descendants' methods, in another class's and in the program, as dcc64
  37.0 reports them (TO-DO-PAS "Native Pascal: E2003 and E2362 for Private and Protected Members Used From Outside"):
  one the code cannot reach, named bare or in a with statement, is undeclared (E2003, once in a routine), after a dot
  E2361 or E2362. After a value, a protected one is reached through a class of this unit alone (the method's own class,
  a hack class), a strict protected one through the method's own class alone; after a type's name, in descendants'
  methods. dcc64's lines. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  OutsideBase, OutsideMid;

type
  TDerived = class(TMid)
    procedure Use(Other: TBase; M: TMid; D: TDerived);
    procedure UseCasts(Other: TBase);
    class procedure ClassUse;
  end;

  TDeeper = class(TDerived);
  THack = class(TBase);
  TBaseClass = class of TBase;

  TNestHost = class(TBase)
  type
    TInner = class
      procedure Touch(H: TNestHost);
    end;
  end;

  TOther = class
    procedure Use(B: TBase);
  end;

procedure TDerived.Use(Other: TBase; M: TMid; D: TDerived);
begin
  FPrivate := 1;
  FStrict := 1;
  Self.FPrivate := 1;
  Self.FStrict := 1;
  PrivM;
  FProtected := 1;
  FStrictProtected := 1;
  Self.FProtected := 1;
  Self.FStrictProtected := 1;
  Other.FProtected := 1;
  Other.FStrictProtected := 1;
  M.FProtected := 1;
  M.FStrictProtected := 1;
  D.FProtected := 1;
  D.FStrictProtected := 1;
  Other.Hidden;
  TBase.ClassHidden;
  TMid.ClassHidden;
  ClassHidden;
  TBase.ClassStrict;
  ClassStrict;
  with Other do FProtected := 1;
  with Other do FPrivate := 1;
  with Other do FStrictProtected := 1;
  with Other do Hidden;
  Other.FPrivate := 1;
  Other.FStrict := 1;
end;

procedure TDerived.UseCasts(Other: TBase);
var
  C: TBaseClass;
begin
  TDerived(Other).FProtected := 1;
  TDerived(Other).FStrictProtected := 1;
  THack(Other).FProtected := 1;
  THack(Other).FStrictProtected := 1;
  TDeeper(Other).FProtected := 1;
  TDeeper(Other).FStrictProtected := 1;
  Other.ClassHidden;
  Other.ClassStrict;
  C := TBase;
  C.ClassHidden;
  C.ClassStrict;
  with Other do FStrict := 1;
  with Other do PrivM;
end;

class procedure TDerived.ClassUse;
begin
  Self.ClassHidden;
  Self.ClassStrict;
  TDerived.ClassStrict;
  ClassHidden;
end;

procedure TNestHost.TInner.Touch(H: TNestHost);
begin
  H.FProtected := 1;
  H.FStrictProtected := 2;
end;

procedure TOther.Use(B: TBase);
begin
  with B do FPrivate := 1;
  with B do FStrict := 1;
  with B do FProtected := 1;
  with B do FStrictProtected := 1;
  TBase.ClassHidden;
  TBase.ClassStrict;
  FPrivate := 1;
end;

var
  B: TBase;

begin
  B := TBase.Create;
  with B do FStrict := 1;
  with B do FProtected := 1;
  with B do Hidden;
  with THack(B) do FProtected := 1;
  with THack(B) do FStrictProtected := 1;
  with THack(B) do Hidden;
  THack(B).FStrictProtected := 1;
  TBase.ClassHidden;
  TBase.ClassStrict;
  THack.ClassHidden;
  THack.ClassStrict;
  B.Free;
end.
