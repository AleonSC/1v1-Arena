from kit import *
CAM=((0,-4.35,1.78),(0,1.5,1.88),62)
def grid():
    for r in range(3):
        for c in range(7 if r!=1 else 6):
            yield r,c,(c-(3 if r!=1 else 2.5))*.45,2.45-r*.43
GONE={(0,1):0,(0,5):1,(1,1):0,(1,4):1,(2,2):0,(2,5):1,(1,0):0}   # who popped it
NOW=(0,3)                                                          # popping right now
def balloon_profile(r):
    p=[(.004*r/.15,-1.36*r),(.17*r,-1.34*r),(.07*r,-1.2*r)]
    for i in range(1,24):
        a=i/24*math.pi; z=-math.cos(a); p.append((r*math.sin(a)*(1+.0*z),z*r*(1.18 if z<0 else 1.02)))
    p.append((.001,1.02*r)); return p
def gun(m_metal,m_grip,m_dark,m_trim,s=1,fat=1):
    """A revolver, barrel along +y, grip down, trigger at the origin."""
    f=fat
    with at(s=s):
        cyl((0,.05,.06),(0,.36,.06),.026*f,m_metal); cyl((0,.33,.06),(0,.375,.06),.033*f,m_trim); cyl((0,.374,.06),(0,.3765,.06),.017*f,m_dark)
        box((0,.2,.06+.03*f),(.012,.3,.012),m_metal,.003); box((0,.35,.06+.045*f),(.01,.03,.022),m_trim,.003)
        box((0,.1,.03*f),(.02*f,.22,.025),m_metal,.006)
        cyl((0,-.045,.05),(0,.055,.05),.05*f,m_metal,n=30,bevel=.008)
        for i in range(6): a=i/6*math.tau; cyl((.05*f*math.cos(a),-.02,.05+.05*f*math.sin(a)),(.05*f*math.cos(a),.058,.05+.05*f*math.sin(a)),.013*f,m_dark,n=12,bevel=0)
        box((0,-.07,.045),(.034*f,.05,.1),m_metal,.012); box((0,0,-.01),(.03*f,.14,.02),m_metal,.006)
        torus((0,.005,-.03),.03,.006*f,m_trim,(0,90,0)); box((0,-.005,-.03),(.008,.008,.035),m_metal,.002,(20,0,0))
        box((0,-.105,.1),(.014,.02,.05),m_trim,.005,(-35,0,0))
        with at((0,-.1,-.045),(-24,0,0)): box((0,0,0),(.036*f,.062,.15),m_grip,.017); ball((0,-.004,-.075),.03*f,m_grip,(.75,1.1,.7))
