program MethodPointerParts;

{$APPTYPE CONSOLE}

{ A method pointer's parts as Delphi's TMethod (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods
  by Name", "Platform: A Delegate's Code"): TMethod(E)'s code and object, a virtual method's code its override's, a class
  method's object its class; TMethod's comparisons; @E = @F comparing the code alone, two objects' handlers of one method
  equal; @E and @Obj.Event as pointers, SysUtils' DelegatesEqual of them; a method pointer made of a TMethod and called, nil
  where its code is nil; @TFoo.Method; a class's published methods by name and by code (MethodAddress, MethodName), its
  ancestors' too, whatever the letters' case; and a published event read and written as a TMethod (GetMethodProp,
  SetMethodProp), as TReader binds a form's events. }

uses
  System.SysUtils, System.Classes, System.TypInfo;

type
  TBase = class(TPersistent)
  private
    FOnChange: TNotifyEvent;
    FTag: Integer;
  public
    constructor Create(ATag: Integer);
    procedure Click(Sender: TObject);
    procedure DoIt(Sender: TObject); virtual;
    class procedure ClassClick(Sender: TObject);
  published
    procedure Handler(Sender: TObject);
    procedure Other(Sender: TObject);
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
  end;
  TDerived = class(TBase)
  public
    procedure DoIt(Sender: TObject); override;
  published
    procedure Extra(Sender: TObject);
  end;

constructor TBase.Create(ATag: Integer); begin inherited Create; FTag := ATag; end;
procedure TBase.Click(Sender: TObject); begin WriteLn('Click ', FTag); end;
procedure TBase.DoIt(Sender: TObject); begin WriteLn('TBase.DoIt ', FTag); end;
class procedure TBase.ClassClick(Sender: TObject); begin WriteLn('ClassClick ', ClassName); end;
procedure TBase.Handler(Sender: TObject); begin WriteLn('Handler ', FTag); end;
procedure TBase.Other(Sender: TObject); begin WriteLn('Other ', FTag); end;
procedure TDerived.DoIt(Sender: TObject); begin WriteLn('TDerived.DoIt ', FTag); end;
procedure TDerived.Extra(Sender: TObject); begin WriteLn('Extra ', FTag); end;

var
  A, B: TBase;
  D: TBase;
  E, E2: TNotifyEvent;
  M: TMethod;
  P: Pointer;
begin
  A := TBase.Create(1);
  B := TBase.Create(2);
  D := TDerived.Create(3);
  E := A.Click;
  M := TMethod(E);
  WriteLn('data ', M.Data = Pointer(A), ' code ', M.Code = @TBase.Click, ' ', TMethod(E).Code = @TBase.Click, ' ', TMethod(E).Data = Pointer(A));
  P := @E;
  WriteLn('@E ', P = M.Code, ' ', P = @TBase.Click);
  E2 := B.Click;
  WriteLn('@E = @E2 ', @E = @E2, ' E = E2 ', TMethod(E) = TMethod(E2), ' code ', TMethod(E).Code = TMethod(E2).Code, ' data ', TMethod(E).Data = TMethod(E2).Data);
  E2 := A.Click;
  WriteLn('same ', TMethod(E) = TMethod(E2), ' <> ', TMethod(E) <> TMethod(E2), ' >= ', TMethod(E) >= TMethod(E2), ' > ', TMethod(E) > TMethod(E2),
    ' <= ', TMethod(E) <= TMethod(E2), ' < ', TMethod(E) < TMethod(E2));
  E2 := A.Other;
  WriteLn('other ', @E = @E2, ' ', TMethod(E) = TMethod(E2), ' ', @E <> @E2);
  E := D.DoIt;
  WriteLn('virtual ', TMethod(E).Code = @TDerived.DoIt, ' ', TMethod(E).Code = @TBase.DoIt, ' ', TMethod(E).Data = Pointer(D));
  E(nil);
  E := TBase.ClassClick;
  WriteLn('class ', TMethod(E).Data = Pointer(TBase), ' ', TMethod(E).Code = @TBase.ClassClick);
  E := D.ClassClick;
  WriteLn('class of object ', TMethod(E).Data = Pointer(TDerived));
  E(nil);
  M.Code := @TBase.Click;
  M.Data := B;
  E := TNotifyEvent(M);
  E(nil);
  WriteLn('assigned ', Assigned(E));
  M.Code := nil;
  E := TNotifyEvent(M);
  WriteLn('assigned nil code ', Assigned(E));
  E := nil;
  WriteLn('nil ', TMethod(E).Code = nil, ' ', TMethod(E).Data = nil);
  A.OnChange := A.Handler;
  B.OnChange := B.Handler;
  WriteLn('@property ', @A.OnChange = @B.OnChange, ' ', DelegatesEqual(@A.OnChange, @B.OnChange));
  WriteLn('MethodAddress ', A.MethodAddress('Handler') = @TBase.Handler, ' ', A.MethodAddress('handler') = @TBase.Handler, ' ', A.MethodAddress('Click') = nil,
    ' ', TBase.MethodAddress('Other') = @TBase.Other, ' ', D.MethodAddress('Handler') = @TBase.Handler, ' ', D.MethodAddress('Extra') = @TDerived.Extra,
    ' ', A.MethodAddress('Extra') = nil, ' ', A.MethodAddress('Missing') = nil);
  WriteLn('MethodName ', A.MethodName(@TBase.Handler), ' ', D.MethodName(@TDerived.Extra), ' ', D.MethodName(@TBase.Other), ' [', A.MethodName(nil), '] [',
    A.MethodName(@TBase.Click), ']');
  M := GetMethodProp(B, 'OnChange');
  WriteLn('GetMethodProp ', M.Code = @TBase.Handler, ' ', M.Data = Pointer(B));
  M.Code := A.MethodAddress('Other');
  M.Data := A;
  SetMethodProp(B, 'OnChange', M);
  B.OnChange(nil);
  M.Code := nil;
  M.Data := nil;
  SetMethodProp(B, 'OnChange', M);
  WriteLn('cleared ', Assigned(B.OnChange));
  M := GetMethodProp(B, 'OnChange');
  WriteLn('nil prop ', M.Code = nil, ' ', M.Data = nil);
  WriteLn('kind ', Ord(PropType(B, 'OnChange')), ' ', GetPropInfo(B, 'OnChange')^.PropType^^.Name);
  A.Free;
  B.Free;
  D.Free;
end.

(* Output:
data TRUE code TRUE TRUE TRUE
@E TRUE TRUE
@E = @E2 TRUE E = E2 FALSE code TRUE data FALSE
same TRUE <> FALSE >= TRUE > FALSE <= TRUE < FALSE
other FALSE FALSE TRUE
virtual TRUE FALSE TRUE
TDerived.DoIt 3
class TRUE TRUE
class of object TRUE
ClassClick TDerived
Click 2
assigned TRUE
assigned nil code FALSE
nil TRUE TRUE
@property TRUE TRUE
MethodAddress TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE
MethodName Handler Extra Other [] []
GetMethodProp TRUE TRUE
Other 1
cleared FALSE
nil prop TRUE TRUE
kind 8 TNotifyEvent
*)
