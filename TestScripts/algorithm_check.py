# Python port of Core/GaussianSolver.cs + MatrixParser.cs logic (same steps, same order).
import re, copy
EPS=1e-9
def z(v): return abs(v)<EPS
def fmt(v):
    if z(v): return "0"
    r=round(v)
    if abs(v-r)<1e-9: return str(int(r))
    for d in range(2,101):
        n=v*d
        if abs(n-round(n))<1e-7: return f"{int(round(n))}/{d}"
    return f"{v:.4f}".rstrip('0')
def eliminate(a,used,lead_one,clear_above,steps):
    rows,cols=len(a),len(a[0]); piv=[]; pr=0
    for col in range(used):
        if pr>=rows: break
        f=-1
        for r in range(pr,rows):
            if not z(a[r][col]): f=r;break
        if f==-1: steps.append(f"Column {col+1} has no pivot"); continue
        if f!=pr:
            a[f],a[pr]=a[pr],a[f]; steps.append(f"R{pr+1} <-> R{f+1}")
        piv.append(col)
        if lead_one and abs(a[pr][col]-1)>EPS:
            p=a[pr][col]
            for c in range(cols):
                a[pr][c]/=p
                if z(a[pr][c]): a[pr][c]=0
            a[pr][col]=1; steps.append(f"R{pr+1} / {fmt(p)}")
        def clear(t):
            if z(a[t][col]): return
            fac=a[t][col]/a[pr][col]
            for c in range(cols):
                a[t][c]-=fac*a[pr][c]
                if z(a[t][c]): a[t][c]=0
            a[t][col]=0; steps.append(f"R{t+1} -= {fmt(fac)} R{pr+1}")
        for r in range(pr+1,rows): clear(r)
        if clear_above:
            for r in range(pr): clear(r)
        pr+=1
    return piv
def expr_text(e,pn):
    parts=[]
    if not z(e[0]): parts.append(fmt(e[0]))
    for k in range(1,len(e)):
        if z(e[k]): continue
        s=abs(e[k]); num="" if abs(s-1)<EPS else fmt(s)
        if '/' in num: num=f"({num})"
        t=num+pn[k-1]
        parts.append((("-" if e[k]<0 else "")+t) if not parts else (("-" if e[k]<0 else "+")+" "+t))
    return "0" if not parts else " ".join(parts)
def solve(aug,names,reduced):
    a=copy.deepcopy(aug); rows=len(a); n=len(a[0])-1; steps=[]
    piv=eliminate(a,n,True,reduced,steps)
    for r in range(rows):
        if all(z(a[r][c]) for c in range(n)) and not z(a[r][n]): return a,"NoSolution",["none"],steps
    free=[c for c in range(n) if c not in piv]
    ex=[[0]*(len(free)+1) for _ in range(n)]
    for k,c in enumerate(free): ex[c][k+1]=1
    pn=["t"] if len(free)==1 else [f"t{i+1}" for i in range(len(free))]
    for row in range(len(piv)-1,-1,-1):
        pc=piv[row]; e=[0]*(len(free)+1); e[0]=a[row][n]
        for c in range(pc+1,n):
            if z(a[row][c]): continue
            for k in range(len(e)): e[k]-=a[row][c]*ex[c][k]
        for k in range(len(e)):
            e[k]/=a[row][pc]
            if abs(e[k])<EPS: e[k]=0
        ex[pc]=e
    lines=[f"{names[v]} = {pn[free.index(v)]} (free)" if v in free else f"{names[v]} = {expr_text(ex[v],pn)}" for v in range(n)]
    return a,("Unique" if not free else "Infinite"),lines,steps
def mat(a): return "\n".join("  "+" ".join(fmt(x).rjust(4) for x in r) for r in a)
def parse_eq(text):
    eqs=[l.strip() for l in text.splitlines() if l.strip()]; parsed=[]; names=[]
    for eq in eqs:
        L,R=re.sub(r'\s+','',eq).split('=')
        def expr(s):
            d={}
            for m in re.finditer(r'[+-]?[^+-]+',s):
                t=m.group(); sg=-1 if t[0]=='-' else 1; t=t.lstrip('+-').replace('*','')
                mm=re.match(r'^((?:\d+(?:\.\d*)?|\.\d+)?)([A-Za-z][A-Za-z0-9]*)$',t)
                if mm: d[mm.group(2)]=d.get(mm.group(2),0)+sg*(float(mm.group(1)) if mm.group(1) else 1)
                else: d['#c']=d.get('#c',0)+sg*float(t)
            return d
        l,r=expr(L),expr(R); row={}
        for k in list(l)+[q for q in r if q not in l]:
            if k!='#c': row[k]=l.get(k,0)-r.get(k,0)
        row['#rhs']=r.get('#c',0)-l.get('#c',0); parsed.append(row)
        for k in row:
            if k!='#rhs' and k not in names: names.append(k)
    return [[p.get(v,0) for v in names]+[p['#rhs']] for p in parsed],names
def final_text(A,names,reduced):
    a,typ,lines,st=solve(A,names,reduced); rows=len(a); n=len(names); out=[]
    piv=[next((c for c in range(n) if not z(a[r][c])),None) for r in range(rows)]
    piv=[c for c in piv if c is not None]; free=[c for c in range(n) if c not in piv]
    if typ=="NoSolution":
        r=[r for r in range(rows) if all(z(a[r][c]) for c in range(n)) and not z(a[r][n])][0]
        out+=["The system has NO solution.","","Why?",f"- Row {r+1} of the final matrix reads  0 = {fmt(a[r][n])}.",
              f"- All the variables have coefficient 0 in this row, but the constant is {fmt(a[r][n])} (not 0).",
              f"- That means 0 = {fmt(a[r][n])}, which is impossible, so no values of the variables can satisfy all the equations."]
    elif typ=="Unique":
        out+=["The system has ONE solution:",""]+lines+["","Why?","- There is no contradiction (no row of the form 0 = a non-zero number).",
              f"- Every variable column has a pivot (a leading 1): {len(piv)} pivots for {n} variables.","- So each variable has exactly one value."]
    else:
        out+=["The system has INFINITELY MANY solutions.","General solution (t can be any number):",""]+lines+["","Why?"]
        for r in range(rows):
            if all(z(a[r][c]) for c in range(n)): out.append(f"- Row {r+1}: all the coefficients are 0 and the constant is 0 (0 = 0). This equation gives no new information.")
        if rows<n: out.append(f"- There are fewer equations ({rows}) than variables ({n}).")
        out.append(f"- There is no contradiction, but there are only {len(piv)} pivots for {n} variables.")
        out.append(f"- The variable(s) {', '.join(names[c] for c in free)} have no pivot, so they are free: they can take any value.")
    return "\n".join(out)

if __name__=="__main__":
    import sys
    cases=[
     ("1 Unique (3x3)","x + y + z = 6\n2y + 5z = -4\n2x + 5y - z = 27"),
     ("2 Infinite","x + 2y + z = 4\n2x + 4y + 2z = 8\nx - y = 1"),
     ("3 No solution","x + y = 2\n2x + 2y = 5"),
     ("4 More eq than vars (consistent)","x + y = 3\nx - y = 1\n2x + y = 5"),
     ("4b More eq than vars (inconsistent)","x + y = 3\nx - y = 1\n2x + y = 6"),
     ("5 Fewer eq than vars","x + y + z = 6\ny + 2z = 7"),
     ("6 Zero entry needs row swap","y + z = 3\nx + y = 2\n2x + y + z = 5"),
     ("named vars a,b","2a + 3b = 8\na - b = -1"),
     ("zero system","0x + 0y = 0\n0x + 0y = 0"),
    ]
    for title,text in cases:
        A,names=parse_eq(text)
        print("=== ",title,"  vars:",names)
        for red,lab in ((False,"Gaussian"),(True,"Gauss-Jordan")):
            f,t,lines,st=solve(A,names,red)
            print(f"[{lab}] {t}: {'; '.join(lines)}   ({len(st)} ops)")
    print('\n=== FINAL RESULT TEXT PREVIEW')
    for title,text in [cases[0],cases[1],cases[2],cases[5]]:
        A,names=parse_eq(text); print('---',title); print(final_text(A,names,False))
    print("\n=== 7/8 general matrices (no constants column)")
    for name,M in [("3x4 rectangular",[[1,2,3,4],[2,4,6,9],[1,0,1,1]]),("needs swap",[[0,0,2,4],[0,3,1,1],[1,1,1,1]]),("2x5",[[2,4,6,8,10],[1,2,3,5,6]]),("rank1 3x3",[[1,2,3],[2,4,6],[3,6,9]])]:
        for red,lab in ((False,"REF"),(True,"RREF")):
            a=copy.deepcopy(M); st=[]; eliminate(a,len(a[0]),True,red,st)
            print(name,lab,"->",[[fmt(x) for x in r] for r in a],f"({len(st)} ops)")
