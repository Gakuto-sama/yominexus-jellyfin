(() => {
    const id = "yominexus-connector-script";
    const source = document.currentScript?.src;
    if (!source || document.getElementById(id)) return;
    // The bridge mounts when Jellyfin renders its header and checks the session
    // for each request. Loading must also work after a long stay on login.
    const script = document.createElement("script");
    script.id = id;
    script.src = new URL("bridge.js", source).href;
    script.addEventListener("error", () => script.remove(), {once: true});
    document.head.append(script);
})();
