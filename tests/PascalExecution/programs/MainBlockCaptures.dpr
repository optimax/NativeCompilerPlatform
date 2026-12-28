program MainBlockCaptures;
{ Inline variables of a program's main block, and of a unit's initialization and finalization sections, that anonymous
  methods capture, as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: An Inline Variable of a Program's Main Block
  Captured by an Anonymous Method"): an Integer, a string, an interface and a custom managed record, captured by methods
  called in the block, by one kept in a unit's global and called by its finalization after the block, in an inner block
  and in a loop. They are fields of the block's frame, made as the block starts, after the program's class constructors
  and its globals' Initialize, a managed record's begun then, the last captured first, neither where it is declared nor at
  its block's end, a call given to one through a temporary and Assign; the frame is held as a global of the program's,
  released after its other globals are finalized, before its class destructors, the first captured first, or when the
  last method holding it goes, if later. An initialization section's frame so too, made as the section starts, after the
  unit's globals' Initialize, released after them; a finalization section's made as it starts and released as it ends,
  before the unit's globals are finalized. Every line is dcc64 37.0's output, at -$O- and -$O+ alike. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils,
  MainBlockCapturesLog,
  MainBlockCapturesSection;

type
  TSpecial = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

class constructor TSpecial.Create;
begin
  Note('program cc');
end;

class destructor TSpecial.Destroy;
begin
  Note('program cd');
end;

class procedure TSpecial.Touch;
begin
  Note('touch');
end;

var
  G: TR;
  P: TProc;
  H: TR;

begin
  Show('start');
  var L: TR;
  var N: Integer := 5;
  var S: string := IntToStr(N * 11);
  var I: IInterface := TNoisy.Create('main');
  var M: TR;
  var V: TR := MakeR(3);
  var U: TR;
  Note('declared L' + IntToStr(L.V) + ' M' + IntToStr(M.V) + ' V' + IntToStr(V.V) + ' U' + IntToStr(U.V) + ' G' + IntToStr(G.V));
  Show('declared');
  try
    TSpecial.Touch;
    P := procedure
      begin
        Note('in L' + IntToStr(L.V) + ' M' + IntToStr(M.V) + ' N' + IntToStr(N) + ' S' + S + ' V' + IntToStr(V.V));
        Inc(N);
        L.V := L.V + 1;
      end;
    P;
    Show('called');
    Hook := procedure
      begin
        Note('hook L' + IntToStr(L.V) + ' N' + IntToStr(N) + ' S' + S + ' I' + IntToStr(Ord(I <> nil)));
      end;
    var X: TR;
    Note('try X' + IntToStr(X.V));
    begin
      var K: TR;
      Note('inner K' + IntToStr(K.V));
      P := procedure
        begin
          Note('in K' + IntToStr(K.V) + ' X' + IntToStr(X.V) + ' L' + IntToStr(L.V));
        end;
      P;
      Show('inner block');
    end;
    for var J := 1 to 2 do
    begin
      var Q: TR;
      Note('loop' + IntToStr(J) + ':' + IntToStr(Q.V));
      Q.V := Q.V + J;
      P := procedure
        begin
          Note('inloop Q' + IntToStr(Q.V) + ' J' + IntToStr(J));
        end;
      P;
    end;
    Show('loop');
    L := MakeR(4);
    Note('assigned L' + IntToStr(L.V));
    Show('assigned');
    P := procedure
      begin
        var Own: TR;
        Note('own' + IntToStr(Own.V) + ' L' + IntToStr(L.V));
      end;
    P;
    Show('own');
    P := nil;
    Note('after N' + IntToStr(N) + ' L' + IntToStr(L.V) + ' H' + IntToStr(H.V));
    Show('main');
  except
    on E: Exception do WriteLn('Exception ', E.ClassName, ': ', E.Message);
  end;
  Show('end of block');
end.

(* Libraries: MainBlockCapturesLog MainBlockCapturesSection *)

(* Output:
sect initialization: I10 I20 I30 sect init10 sect declared30 secthook L30 sect
start: program cc I40 I50 I60 I70 I80 I90 I100 I110
declared: create main I120 MakeR3:120 A90<123 F123 I130 declared L110 M100 V123 U130 G40
called: touch in L110 M100 N5 S55 V123
inner block: try X70 inner K80 in K80 X70 L111
loop: loop1:60 inloop Q61 J1 loop2:61 inloop Q63 J2
assigned: I140 MakeR4:140 A111<144 F144 assigned L144
own: I150 own150 L144 F150
main: after N6 L144 H50
end of block: 
sect finalization: F130 F40 F50 program cd I160 sect fin20 create sect sectfin K160 I1 hook L144 N6 S55 I1 secthook L31 sect
last: F160 destroy sect F144 F100 F123 destroy main F80 F70 F63 F10 F20 F31
*)
