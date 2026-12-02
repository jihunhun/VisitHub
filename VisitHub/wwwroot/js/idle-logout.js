// 무활동 자동 로그아웃 (로그인 사용자 화면 전용, IdleLogoutWatcher 컴포넌트에서 시작)
//
// - 마지막 활동 시각을 localStorage에 저장해 여러 탭이 공유한다.
//   (로그인 쿠키가 탭 간에 공유되므로, 한 탭에서 활동 중이면 다른 탭도 로그아웃하지 않음)
// - 로그아웃 직전 경고 구간에 들어가면 Blazor 컴포넌트에 남은 시간을 알려 안내 창을 띄운다.
// - 시간이 다 되면 MainLayout의 로그아웃 폼(#logout-form)을 제출한다. (POST + 안티포저리 토큰)
//   다른 탭은 먼저 로그아웃한 탭의 신호를 받아 로그인 페이지로 이동한다.

window.visitHubIdle = (function () {
    "use strict";

    var ACTIVITY_KEY = "visithub:lastActivity";
    var LOGOUT_KEY = "visithub:idleLogoutAt";
    var ACTIVITY_EVENTS = ["mousemove", "mousedown", "keydown", "scroll", "touchstart", "wheel"];
    var WRITE_THROTTLE_MS = 5000; // 활동 기록은 5초에 한 번만 저장

    var state = null;

    function now() { return Date.now(); }

    function readLastActivity() {
        try {
            var value = parseInt(localStorage.getItem(ACTIVITY_KEY), 10);
            return isNaN(value) ? state.localLastActivity : Math.max(value, state.localLastActivity);
        } catch (e) {
            return state.localLastActivity; // 저장소를 쓸 수 없으면 현재 탭 기준
        }
    }

    function markActivity(force) {
        if (!state || state.loggingOut) return;
        // 경고 창이 떠 있는 동안에는 "계속 사용" 버튼으로만 연장 (마우스만 움직여도 사라지지 않도록)
        if (state.warning && !force) return;

        var t = now();
        state.localLastActivity = t;
        if (force || t - state.lastWrite > WRITE_THROTTLE_MS) {
            state.lastWrite = t;
            try { localStorage.setItem(ACTIVITY_KEY, String(t)); } catch (e) { /* 무시 */ }
        }
    }

    function onActivity() { markActivity(false); }

    function onStorage(e) {
        // 다른 탭에서 자동 로그아웃을 실행한 경우 이 탭도 로그인 페이지로 이동
        if (e.key === LOGOUT_KEY && e.newValue && state && !state.loggingOut) {
            state.loggingOut = true;
            setTimeout(function () { location.href = "/login?error=idle"; }, 1500);
        }
    }

    function tick() {
        if (!state || state.loggingOut) return;

        var idle = now() - readLastActivity();
        var remaining = state.timeoutMs - idle;

        if (remaining <= 0) {
            logout(true);
            return;
        }

        if (remaining <= state.warningMs) {
            state.warning = true;
            state.dotnet.invokeMethodAsync("OnWarning", Math.ceil(remaining / 1000));
        } else if (state.warning) {
            // 다른 탭에서 활동이 있어 경고 구간을 벗어난 경우
            state.warning = false;
            state.dotnet.invokeMethodAsync("OnActive");
        }
    }

    function logout(isIdle) {
        if (!state || state.loggingOut) return;
        state.loggingOut = true;

        // 다른 탭에 로그아웃 신호 (먼저 신호를 남긴 탭만 실제 로그아웃 요청)
        var alreadyStarted = false;
        try {
            var last = parseInt(localStorage.getItem(LOGOUT_KEY), 10);
            alreadyStarted = !isNaN(last) && now() - last < 10000;
            if (!alreadyStarted) localStorage.setItem(LOGOUT_KEY, String(now()));
        } catch (e) { /* 무시 */ }

        if (alreadyStarted) {
            location.href = "/login?error=idle";
            return;
        }

        var form = document.getElementById("logout-form");
        if (!form) { location.href = "/login?error=idle"; return; }

        var reason = form.querySelector("input[name=reason]");
        if (reason) reason.value = isIdle ? "idle" : "";
        form.submit();
    }

    return {
        /** 감시 시작 (dotnet: DotNetObjectReference, timeoutMs: 로그아웃까지 시간, warningMs: 경고 표시 구간) */
        start: function (dotnet, timeoutMs, warningMs) {
            this.stop();
            state = {
                dotnet: dotnet,
                timeoutMs: timeoutMs,
                warningMs: warningMs,
                localLastActivity: now(),
                lastWrite: 0,
                warning: false,
                loggingOut: false,
                timer: setInterval(tick, 1000)
            };
            markActivity(true);
            ACTIVITY_EVENTS.forEach(function (name) {
                document.addEventListener(name, onActivity, { passive: true, capture: true });
            });
            window.addEventListener("storage", onStorage);
        },

        /** "계속 사용" 버튼: 경고를 닫고 활동 시각 갱신 */
        keepAlive: function () {
            if (!state) return;
            state.warning = false;
            markActivity(true);
        },

        /** "로그아웃" 버튼: 즉시 로그아웃 */
        logoutNow: function () { logout(false); },

        /** 감시 중지 (컴포넌트 해제 시) */
        stop: function () {
            if (!state) return;
            clearInterval(state.timer);
            ACTIVITY_EVENTS.forEach(function (name) {
                document.removeEventListener(name, onActivity, { capture: true });
            });
            window.removeEventListener("storage", onStorage);
            state = null;
        }
    };
})();
