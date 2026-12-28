program NilOverloadTies;
{ nil given to overloads it ranks alike, E2251 as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Supports of nil"):
  two typed pointers, a procedural type and a method pointer, an interface and a reference to type, two classes, two
  interfaces or two class references neither of which descends from the other, whatever their depths, two dynamic
  arrays, two reference to types. Written for these checks. }

type
  IFoo = interface ['{11111111-2222-4333-8444-555555555551}'] end;
  IBar = interface ['{11111111-2222-4333-8444-555555555552}'] end;
  IBarChild = interface(IBar) ['{11111111-2222-4333-8444-555555555553}'] end;
  TFoo = class end;
  TBar = class end;
  TBarChild = class(TBar) end;
  TFooClass = class of TFoo;
  TBarClass = class of TBar;
  TPlainProc = procedure;
  TMethodProc = procedure of object;
  TRefProc = reference to procedure;
  TRefProcChild = reference to procedure(A: Integer);
  TIntArray = array of Integer;
  TStrArray = array of string;

procedure Pointers(P: PChar); overload; begin end;
procedure Pointers(P: PInteger); overload; begin end;
procedure Procs(P: TPlainProc); overload; begin end;
procedure Procs(P: TMethodProc); overload; begin end;
procedure Reference(P: IFoo); overload; begin end;
procedure Reference(P: TRefProc); overload; begin end;
procedure Classes(P: TFoo); overload; begin end;
procedure Classes(P: TBarChild); overload; begin end;
procedure Interfaces(P: IFoo); overload; begin end;
procedure Interfaces(P: IBarChild); overload; begin end;
procedure ClassRefs(P: TFooClass); overload; begin end;
procedure ClassRefs(P: TBarClass); overload; begin end;
procedure Arrays(P: TIntArray); overload; begin end;
procedure Arrays(P: TStrArray); overload; begin end;
procedure References(P: TRefProc); overload; begin end;
procedure References(P: TRefProcChild); overload; begin end;

begin
  Pointers(nil);
  Procs(nil);
  Reference(nil);
  Classes(nil);
  Interfaces(nil);
  ClassRefs(nil);
  Arrays(nil);
  References(nil);
end.
