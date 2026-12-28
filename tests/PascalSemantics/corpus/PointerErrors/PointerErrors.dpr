program PointerErrors;
{ Pointers assigned to classes, class references, interfaces and method pointers (TO-DO-PAS "npas: Untyped Pointers
  Assigned to Classes and Class References"), as dcc64 37.0 takes them: an untyped pointer to a class and to a class
  reference, a typed one to a class reference; a typed one to a class is E2010, and so is an untyped one to an interface
  or a method pointer. Written for these checks. }

type
  TThing = class
  end;
  TThingClass = class of TThing;
  TEvent = procedure of object;

var
  P: Pointer;
  Q: PInteger;
  O: TObject;
  T: TThing;
  C: TClass;
  D: TThingClass;
  I: IInterface;
  M: TEvent;

begin
  P := nil;
  Q := nil;
  O := P;
  T := P;
  C := P;
  D := P;
  C := Q;
  D := Q;
  O := Q;
  I := P;
  M := P;
end.
