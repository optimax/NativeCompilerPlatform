program UnrelatedClassTests;

{$APPTYPE CONSOLE}

{ is and as of an object and a class neither of whose classes descends from the other are E2010 naming the object's type
  and the class, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2010 for is of Unrelated Classes", its probes),
  each on dcc64's line: two classes of their own lines, another unit's (named after it), an alias's (by its class), a
  typecast's and an as's value, two instances of a generic class of other arguments; two on one line both. A class and its
  descendant or ancestor in either order, TObject among them, take them; nil is E2015 beside a class, and E2015 for the
  rest that dcc64 refuses (an interface after is, an untyped pointer, a record, an integer, a class reference's value). }

uses System.Classes;

type
  IFoo = interface
    ['{11111111-2222-3333-4444-555555555555}']
  end;
  IBar = interface
    ['{11111111-2222-3333-4444-666666666666}']
  end;
  INoGuid = interface end;
  TA = class end;
  TB = class(TA) end;
  TC = class end;
  TD = class(TC) end;
  TI = class(TInterfacedObject, IFoo) end;
  TAK = class of TA;
  TR = record end;
  TAlias = TA;
  TG<T> = class end;
  TH<T> = class(TG<T>) end;

var
  A: TA; B: TB; C: TC; D: TD; O: TObject; F: IFoo; Br: IBar; NG: INoGuid; I: TI; AK: TAK; P: Pointer;
  Bo: Boolean; R: TR; N: Integer; L: TList; S: TStringList; GI: TG<Integer>; HI: TH<Integer>; Al: TAlias;
begin
  Bo := D is TA;
  Bo := A is TC;
  Bo := A is TB;
  Bo := B is TA;
  Bo := O is TA;
  Bo := A is TObject;
  Bo := C is TD;
  Bo := A is IFoo;
  Bo := F is IBar;
  Bo := F is TI;
  Bo := F is TA;
  Bo := A is INoGuid;
  Bo := I is IFoo;
  Bo := AK is TC;
  Bo := nil is TA;
  Bo := P is TA;
  Bo := R is TA;
  Bo := N is TA;
  A := D as TA;
  C := A as TC;
  B := A as TB;
  A := B as TA;
  F := A as IFoo;
  Br := F as IBar;
  I := F as TI;
  A := F as TA;
  NG := A as INoGuid;
  C := AK as TC;
  A := P as TA;
  A := nil as TA;
  if (D is TA) and (A is TC) then;
  Bo := L is TStringList;
  Bo := L is TComponent;
  Bo := S is TA;
  Bo := GI is TG<string>;
  Bo := GI is TH<Integer>;
  Bo := GI is TH<string>;
  Bo := HI is TG<string>;
  Bo := Al is TC;
  Bo := A is TAlias;
  Bo := TA(C) is TB;
  Bo := (A as TB) is TC;
  Bo := A.ClassType is TC;
  Bo := A is TA;
end.
