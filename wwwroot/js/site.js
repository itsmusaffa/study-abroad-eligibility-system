// StudyAbroad — client behaviours
document.addEventListener('DOMContentLoaded', function () {
    // Auto-dismiss toasts after 6s
    document.querySelectorAll('.alert-dismissible').forEach(function (el) {
        window.setTimeout(function () {
            if (window.bootstrap) bootstrap.Alert.getOrCreateInstance(el).close();
        }, 6000);
    });
});
