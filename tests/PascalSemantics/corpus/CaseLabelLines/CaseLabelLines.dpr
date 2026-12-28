program CaseLabelLines;

{ A case label's diagnostics on the line of the token after the label, its colon or its comma, where dcc64 37.0's reading
  is (TO-DO-PAS "Native Pascal: A Case Label's Diagnostics on the Line of the Token After It"): E2030 for a duplicate, as
  E2010, W1012, E2011 and W1018 are. Written for these checks. }

type
  TE = (eA, eB, eC);

var
  I: Integer;
  B: Byte;
  E: TE;
  C: Char;

begin
  case I of
    1: ;
    1
    : ;
    2..3,
    3
    : ;
    'a'
    : ;
    4, 'b'
    , 5: ;
    6..'c'
    : ;
    7
    ..
    8: ;
    8
    ..
    9
    : ;
    10: ;
    10 { a comment }
    : ;
    11: ;
    11 // a comment
    : ;
    12: ; 12
    : ;
    13, 14: ;
    15, 13
    , 16: ;
  end;
  case B of
    300
    : ;
    1, 400
    : ;
    500
    ..
    600
    : ;
  end;
  case E of
    eA: ;
    eA
    : ;
    TE(5)
    : ;
    1
    : ;
  end;
  case C of
    'a': ;
    'a'
    : ;
    1
    : ;
    #300
    : ;
  end;
end.
