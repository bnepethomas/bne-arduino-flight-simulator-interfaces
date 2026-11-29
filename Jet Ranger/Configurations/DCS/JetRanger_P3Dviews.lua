_  = function(p) return p end
name = _('JetRanger P3D views')
description = 'JetRanger'
PrmaryWidth = 1920
PrimaryHeight = 1080
Viewports = {
  LEFT = {
    x = 0;
    y = 0;
    width = 1920;
    height = 1080;
    aspect = 1.77777777777778;
    dx = 0;
    dy = 0;
    viewDx = 1.4835;	-- yaw 85 degrees
    viewDy = 0;	-- pitch 0 degrees
    useAbsoluteAnglesShift = true;
  },
  CHIN = {
		x = 2906;
		y = 1080;
		width = 1920;
		height = 1080;
		aspect = 1.777778;
		dx = 0;
		dy = 0;
		viewDx = 0.2269;	-- yaw 13 degrees
		viewDy = -0.8203;	-- pitch -47 degrees
		useAbsoluteAnglesShift = true;
		useAbsoluteFOV = true;
		FOV = 1.56 ;
	},
	  CENTER = {
		x = 1920;
		y = 0;
		width = 1920;
		height = 1080;
		aspect = 1.777778;
		dx = 0;
		dy = 0;
		viewDx = 0;	-- yaw 0 degrees
		viewDy = -0.192;	-- pitch -11 degrees
		useAbsoluteAnglesShift = true;
	},
	RIGHT = {
		x = 3840;
		y = 0;
		width = 1920;
		height = 1080;
		aspect = 1.777778;
		dx = 0;
		dy = 0;
		viewDx = -1.4835;	-- yaw -85 degrees
		viewDy = -0.0698;	-- pitch -4 degrees
		useAbsoluteAnglesShift = true;
	},
}

--UIMainView = Viewports.P1
UI = { x = 1920, y = 0, width = 1920, height = 1080 }
UIMainView = UI
GUI_MAIN_VIEWPORT = Viewports.P1