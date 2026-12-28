program NestedTypeNames;
{ Names in the methods of a nested type, as dcc64 37.0 finds them (TO-DO-PAS "Compile VCL: The VCL's Errors in npas's
  Binding", Vcl.StdCtrls' TScrollBarStyleHook.TScrollWindow): the type's own members first, then the declarations of its
  unit (a constant, routines declared before and after the enclosing type, over the enclosing type's members of the name),
  then the enclosing types' members (a constant and class methods, over the used units' names; class methods of the
  enclosing type called bare), then the used units. And dcc64's way with a name that the unit's code named bare before as
  a used unit's: where the enclosing type has an instance member of the name, which the nested type's methods have no
  object for, they find the used unit's (Services, NestedTypeNamesHook's, named before in TOther.UsesServices, over
  THook's instance method, as StyleServices in Vcl.StdCtrls); the class method ClassServices is still the enclosing
  type's. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, NestedTypeNamesHook;

const
  BeforeK = 'global BeforeK';

function BeforeF: string;
begin
  Result := 'global BeforeF';
end;

type
  TOther = class
    procedure UsesServices;
  end;

  TOuter = class(THook)
  public const
    BeforeK = 'TOuter.BeforeK';
    UK = 'TOuter.UK';
  public type
    TInner = class
      Tag: string;
      procedure Paint;
      procedure Late;
    end;
  public
    class function BeforeF: string; static;
    class function UF: string; static;
    class function IntToStr(I: Integer): string;
    class function Trim(const S: string): string; static;
    function Own: string;
  end;

function Own: string;
begin
  Result := 'global Own';
end;

procedure TOther.UsesServices;
begin
  WriteLn(Services(5), ' ', IntToStr(1));
end;

class function TOuter.BeforeF: string;
begin
  Result := 'TOuter.BeforeF';
end;

class function TOuter.UF: string;
begin
  Result := 'TOuter.UF';
end;

class function TOuter.IntToStr(I: Integer): string;
begin
  Result := 'TOuter.IntToStr';
end;

class function TOuter.Trim(const S: string): string;
begin
  Result := 'TOuter.Trim';
end;

function TOuter.Own: string;
begin
  Result := 'TOuter.Own';
end;

procedure TOuter.TInner.Paint;
begin
  WriteLn(Tag);
  WriteLn(BeforeK);
  WriteLn(BeforeF);
  WriteLn(Own);
  WriteLn(UK);
  WriteLn(UF);
  WriteLn(IntToStr(3));
  WriteLn(Trim(' a '));
  WriteLn(Services);
  WriteLn(ClassServices);
end;

procedure After;
begin
  WriteLn(Trim(' b '));
end;

procedure TOuter.TInner.Late;
begin
  WriteLn(Trim(' c '));
end;

var
  O: TOther;
  W: TOuter.TInner;
begin
  O := TOther.Create;
  O.UsesServices;
  O.Free;
  W := TOuter.TInner.Create;
  W.Tag := 'TInner.Tag';
  W.Paint;
  After;
  W.Late;
  W.Free;
  WriteLn(ClassServices, ' ', Trim(' z '), ' ', UK);
end.

(* Output:
NestedTypeNamesHook.Services 5 1
TInner.Tag
global BeforeK
global BeforeF
global Own
TOuter.UK
TOuter.UF
TOuter.IntToStr
TOuter.Trim
NestedTypeNamesHook.Services 0
THook.ClassServices
b
TOuter.Trim
NestedTypeNamesHook.ClassServices z NestedTypeNamesHook.UK
*)
