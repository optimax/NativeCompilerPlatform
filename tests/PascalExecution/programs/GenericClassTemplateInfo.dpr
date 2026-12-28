program GenericClassTemplateInfo;
{ Generic classes with published members, message and dynamic methods, and System.Rtti tables (TO-DO-PAS "Native Pascal:
  Generic Classes as Templates, Step 4: The Rest of the Information"; Documents/architecture/generics-v1-draft.md, section
  12.11, item 2's part 4), which npas lowers once as templates: published properties of closed types and of T (default,
  nodefault, stored, index, GetPropInfo, Get/SetOrdProp, Get/SetStrProp, Get/SetEnumProp, Get/SetSetProp, Get/SetObjectProp,
  Get/SetMethodProp), published methods (MethodAddress, MethodName) and published fields (FieldAddress); dynamic methods
  overridden in generic and closed descendants; message methods with closed records, untyped var and var M: T, with bare
  inherited and DefaultHandler; and System.Rtti tables (GetType, FindType, GetField, GetProperty, GetMethod, Invoke of
  constructors, instance, dynamic, class and static methods and var parameters, attributes, TArray<T> field, and an alias
  found via FindType without prior construction). dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.TypInfo, System.Rtti,
  GenericClassTemplateInfoUnit;

procedure CheckPublished;
var
  BI: TBox<Integer>;
  BS: TBox<string>;
  SI: TSubBox<Integer>;
  VI: TValBox<Integer>;
  VS: TValBox<string>;
  VD: TValBox<Double>;
  P: TPartner;
  Info: PPropInfo;
  M: TMethod;
  Evt: TNotifyEvent;
  FieldPtr: Pointer;
begin
  WriteLn('-- published');
  P := TPartner.Create(77);
  BI := TBox<Integer>.Create(11, 10);
  BI.FPublishedPartner := P;
  WriteLn('ClassInfo=', BI.ClassInfo = TypeInfo(TBox<Integer>), ' PropCount=', GetTypeData(BI.ClassInfo)^.PropCount);
  SetOrdProp(BI, 'Count', 15);
  WriteLn('Count=', GetOrdProp(BI, 'Count'), ' def=', GetPropInfo(BI, 'Count')^.Default, ' Twice=', GetOrdProp(BI, 'Twice'));
  WriteLn('Name stored empty=', IsStoredProp(BI, 'Name'), ' Flag stored=', IsStoredProp(BI, 'Flag'));
  SetStrProp(BI, 'Name', 'alpha');
  WriteLn('Name=', GetStrProp(BI, 'Name'), ' stored=', IsStoredProp(BI, 'Name'));
  SetEnumProp(BI, 'Color', 'clBlue');
  SetSetProp(BI, 'Colors', '[clRed,clBlue]');
  WriteLn('Color=', GetEnumProp(BI, 'Color'), ' Colors=', GetSetProp(BI, 'Colors', True));
  SetObjectProp(BI, 'Partner', P);
  WriteLn('Partner=', TPartner(GetObjectProp(BI, 'Partner')).Code);

  M.Code := BI.MethodAddress('OnPing');
  M.Data := BI;
  WriteLn('MethodName=', BI.MethodName(M.Code));
  SetMethodProp(BI, 'OnNotify', M);
  Evt := TNotifyEvent(GetMethodProp(BI, 'OnNotify'));
  Evt(BI);

  FieldPtr := BI.FieldAddress('FPublishedPartner');
  WriteLn('FieldAddress match=', FieldPtr = @BI.FPublishedPartner, ' code=', TPartner(PPointer(FieldPtr)^).Code);
  BI.Free;

  BS := TBox<string>.Create('hi', 2);
  M.Code := BS.MethodAddress('OnPing');
  M.Data := BS;
  WriteLn('Str MethodName=', BS.MethodName(M.Code));
  TNotifyEvent(M)(BS);
  BS.Free;

  VI := TValBox<Integer>.Create(11);
  Info := GetPropInfo(VI, 'Val');
  WriteLn('Int.Val kind=', Ord(Info^.PropType^^.Kind), ' name=', Info^.PropType^^.Name, ' def=', Info^.Default);
  SetOrdProp(VI, 'Val', 42);
  WriteLn('Int.Val=', GetOrdProp(VI, 'Val'), ' Get=', VI.Get);
  VI.Free;

  VS := TValBox<string>.Create('hi');
  Info := GetPropInfo(VS, 'Val');
  WriteLn('Str.Val kind=', Ord(Info^.PropType^^.Kind), ' name=', Info^.PropType^^.Name, ' def=', Info^.Default);
  SetStrProp(VS, 'Val', 'world');
  WriteLn('Str.Val=', GetStrProp(VS, 'Val'), ' Get=', VS.Get);
  VS.Free;

  VD := TValBox<Double>.Create(1.5);
  Info := GetPropInfo(VD, 'Val');
  WriteLn('Dbl.Val kind=', Ord(Info^.PropType^^.Kind), ' name=', Info^.PropType^^.Name, ' def=', Info^.Default);
  SetFloatProp(VD, 'Val', 3.5);
  WriteLn('Dbl.Val=', GetFloatProp(VD, 'Val'):0:1, ' Get=', VD.Get:0:1);
  VD.Free;

  SI := TSubBox<Integer>.Create(5, 20);
  WriteLn('Sub.PropCount=', GetTypeData(SI.ClassInfo)^.PropCount, ' Secret.def=', GetPropInfo(SI, 'Secret')^.Default,
    ' Count.def=', GetPropInfo(SI, 'Count')^.Default);
  SetOrdProp(SI, 'Secret', 88);
  WriteLn('Sub.Secret=', GetOrdProp(SI, 'Secret'));
  SI.Free;
  P.Free;
end;

procedure CheckDynamicAndMessages;
var
  B: TBox<Integer>;
  SB: TSubBox<string>;
  MB: TMsgBase<Integer>;
  SM: TSubMsg<Double>;
  CM: TClosedMsg;
  MT: TMsgTyped<TCustomMsg>;
  Ping: TPingMsg;
  Custom: TCustomMsg;
begin
  WriteLn('-- dynamic and messages');
  B := TSubBox<Integer>.Create(1, 1);
  WriteLn('dyn sub<int>=', B.Kind);
  B.Free;
  SB := TSubBox<string>.Create('a', 2);
  WriteLn('dyn sub<str>=', SB.Kind);
  SB.Free;
  B := TIntBox.Create(3, 3);
  WriteLn('dyn intbox=', B.Kind);
  B.Free;

  MB := TMsgBase<Integer>.Create;
  Ping.Msg := 101;
  Ping.Value := 7;
  MB.Dispatch(Ping);
  Ping.Msg := 102;
  Ping.Value := 8;
  MB.Dispatch(Ping);
  Ping.Msg := 199;
  MB.Dispatch(Ping);
  WriteLn('MB=', MB.FLog);
  MB.Free;

  SM := TSubMsg<Double>.Create;
  Ping.Msg := 101;
  Ping.Value := 9;
  SM.Dispatch(Ping);
  WriteLn('SM=', SM.FLog);
  SM.Free;

  CM := TClosedMsg.Create;
  Ping.Msg := 101;
  Ping.Value := 12;
  CM.Dispatch(Ping);
  WriteLn('CM=', CM.FLog);
  CM.Free;

  MT := TMsgTyped<TCustomMsg>.Create;
  Custom.Msg := 103;
  Custom.Payload := 555;
  MT.Dispatch(Custom);
  WriteLn('MT=', MT.FReceived.Payload);
  MT.Free;
end;

procedure ShowAttributes(const Prefix: string; const Attrs: TArray<TCustomAttribute>);
var
  A: TCustomAttribute;
begin
  for A in Attrs do
    if A is TagAttribute then
      WriteLn(Prefix, ' attr=', TagAttribute(A).Text, ':', TagAttribute(A).Level);
end;

procedure CheckRtti;
var
  Ctx: TRttiContext;
  RT, DT: TRttiType;
  F: TRttiField;
  P: TRttiProperty;
  M: TRttiMethod;
  BI: TBox<Integer>;
  BS: TBox<string>;
  BD: TDoubleBox;
  Obj: TObject;
  Args: TArray<TValue>;
  Res: TValue;
begin
  WriteLn('-- rtti');
  Ctx := TRttiContext.Create;
  try
    RT := Ctx.GetType(TypeInfo(TBox<Integer>));
    WriteLn('Name=', RT.Name, ' Qual=', RT.QualifiedName, ' Base=', RT.BaseType.Name,
      ' Find=', Ctx.FindType('GenericClassTemplateInfoUnit.TBox<System.Integer>') = RT);
    ShowAttributes('type', RT.GetAttributes);

    F := RT.GetField('FValue');
    WriteLn('field FValue type=', F.FieldType.Name, ' vis=', Ord(F.Visibility));
    ShowAttributes('field', F.GetAttributes);

    F := RT.GetField('FItems');
    WriteLn('field FItems kind=', Ord(F.FieldType.TypeKind), ' elem=', TRttiDynamicArrayType(F.FieldType).ElementType.Name);

    P := RT.GetProperty('Value');
    WriteLn('prop Value type=', P.PropertyType.Name, ' r=', P.IsReadable, ' w=', P.IsWritable);
    ShowAttributes('prop', P.GetAttributes);

    M := RT.GetMethod('Get');
    WriteLn('method Get ret=', M.ReturnType.Name, ' kind=', Ord(M.MethodKind));
    ShowAttributes('method', M.GetAttributes);

    M := RT.GetMethod('Create');
    Obj := M.Invoke(TBox<Integer>, [TValue.From<Integer>(100), TValue.From<Integer>(5)]).AsObject;
    BI := Obj as TBox<Integer>;
    WriteLn('ctor val=', BI.Get, ' count=', BI.Count);
    WriteLn('rtti field=', RT.GetField('FValue').GetValue(BI).AsInteger);
    RT.GetField('FValue').SetValue(BI, 200);
    WriteLn('rtti prop=', RT.GetProperty('Value').GetValue(BI).AsInteger);
    RT.GetProperty('Value').SetValue(BI, 300);
    WriteLn('rtti Get=', RT.GetMethod('Get').Invoke(BI, []).AsInteger);
    WriteLn('rtti Kind=', RT.GetMethod('Kind').Invoke(BI, []).AsString);
    WriteLn('rtti ItemSize=', RT.GetMethod('ItemSize').Invoke(TBox<Integer>, []).AsInteger);
    WriteLn('rtti FixedTag=', RT.GetMethod('FixedTag').Invoke(TBox<Integer>, []).AsInteger);
    SetLength(Args, 1);
    Args[0] := 7;
    RT.GetMethod('Bump').Invoke(BI, Args);
    WriteLn('rtti Bump delta=', Args[0].AsInteger, ' count=', BI.Count);
    RT.GetMethod('Destroy').Invoke(BI, []);

    RT := Ctx.GetType(TBox<string>);
    BS := TBox<string>.Create('init', 4);
    RT.GetProperty('Value').SetValue(BS, 'rtti-str');
    WriteLn('str Get=', RT.GetMethod('Get').Invoke(BS, []).AsString, ' ItemSize=', RT.GetMethod('ItemSize').Invoke(TBox<string>, []).AsInteger);
    BS.Free;

    DT := Ctx.FindType('GenericClassTemplateInfoUnit.TBox<System.Double>');
    WriteLn('FindType Double=', DT <> nil);
    if DT <> nil then
    begin
      Obj := DT.GetMethod('Create').Invoke(DT.AsInstance.MetaclassType, [TValue.From<Double>(2.5), TValue.From<Integer>(6)]).AsObject;
      BD := Obj as TDoubleBox;
      Res := DT.GetMethod('Get').Invoke(BD, []);
      WriteLn('Double Get=', Res.AsExtended:0:1);
      BD.Free;
    end;
  finally
    Ctx.Free;
  end;
end;

begin
  try
    CheckPublished;
    CheckDynamicAndMessages;
    CheckRtti;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- published
ClassInfo=TRUE PropCount=8
Count=15 def=10 Twice=23
Name stored empty=FALSE Flag stored=FALSE
Name=alpha stored=TRUE
Color=clBlue Colors=[clRed,clBlue]
Partner=77
MethodName=OnPing
OnPing TBox<System.Integer> count=15 sender=TRUE
FieldAddress match=TRUE code=77
destroy TBox<System.Integer> 15
Str MethodName=OnPing
OnPing TBox<System.string> count=2 sender=TRUE
destroy TBox<System.string> 2
Int.Val kind=1 name=Integer def=-2147483648
Int.Val=42 Get=42
Str.Val kind=18 name=string def=-2147483648
Str.Val=world Get=world
Dbl.Val kind=4 name=Double def=-2147483648
Dbl.Val=3.5 Get=3.5
Sub.PropCount=9 Secret.def=3 Count.def=20
Sub.Secret=88
destroy TSubBox<System.Integer> 20
-- dynamic and messages
dyn sub<int>=sub>box:TSubBox<System.Integer>
destroy TSubBox<System.Integer> 1
dyn sub<str>=sub>box:TSubBox<System.string>
destroy TSubBox<System.string> 2
dyn intbox=int>box:TIntBox
destroy TIntBox 3
MB=base101(7,4);raw102(8);default(102);default(199);
SM=sub101(9);base101(9,8);
CM=closed101(12);base101(12,4);
MT=555
-- rtti
Name=TBox<System.Integer> Qual=GenericClassTemplateInfoUnit.TBox<System.Integer> Base=TObject Find=TRUE
type attr=box:2
field FValue type=Integer vis=0
field attr=valfield:1
field FItems kind=17 elem=Integer
prop Value type=Integer r=TRUE w=TRUE
prop attr=valprop:1
method Get ret=Integer kind=1
method attr=getmethod:5
ctor val=100 count=5
rtti field=100
rtti prop=200
rtti Get=300
rtti Kind=box:TBox<System.Integer>
rtti ItemSize=4
rtti FixedTag=99
rtti Bump delta=12 count=12
destroy TBox<System.Integer> 12
str Get=rtti-str ItemSize=8
destroy TBox<System.string> 4
FindType Double=TRUE
Double Get=2.5
destroy TBox<System.Double> 6
*)
